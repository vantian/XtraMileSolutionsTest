import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { Button } from './Button.tsx'
import { SelectField } from './SelectField.tsx'
import { EmptyState, ErrorState } from './StatusMessage.tsx'
import { ToastProvider } from './toast/ToastProvider.tsx'
import { useToast } from './toast/useToast.ts'

const countries = [
  { value: 'ID', label: 'Indonesia' },
  { value: 'US', label: 'United States' },
]

describe('SelectField', () => {
  it('is labelled and reports the chosen value', async () => {
    // Arrange
    const onChange = vi.fn<(value: string) => void>()
    render(<SelectField label="Country" value="" options={countries} onChange={onChange} placeholder="Select a country" />)

    // Act
    await userEvent.selectOptions(screen.getByLabelText('Country'), 'US')

    // Assert
    expect(onChange).toHaveBeenCalledWith('US')
  })

  it('is disabled and busy while loading, and links the hint', () => {
    // Act
    render(<SelectField label="City" value="" options={[]} onChange={vi.fn<(value: string) => void>()} placeholder="Select a city" loading hint="Choose a country first" />)

    // Assert
    const select = screen.getByLabelText('City')
    expect(select).toBeDisabled()
    expect(select).toHaveAttribute('aria-busy', 'true')
    expect(select).toHaveAccessibleDescription('Choose a country first')
    expect(screen.getByRole('option', { name: 'Loading…' })).toBeInTheDocument()
  })
})

describe('Button', () => {
  it('ignores clicks while loading', async () => {
    // Arrange
    const onClick = vi.fn<() => void>()
    render(
      <Button loading onClick={onClick}>
        Save
      </Button>,
    )

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))

    // Assert
    expect(onClick).not.toHaveBeenCalled()
    expect(screen.getByRole('button', { name: 'Save' })).toHaveAttribute('type', 'button')
  })
})

describe('status messages', () => {
  it('ErrorState is announced and retries on demand', async () => {
    // Arrange
    const onRetry = vi.fn<() => void>()
    render(<ErrorState title="Weather unavailable" message="Try later." onRetry={onRetry} />)

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))

    // Assert
    expect(screen.getByRole('alert')).toHaveTextContent('Weather unavailable')
    expect(onRetry).toHaveBeenCalledOnce()
  })

  it('ErrorState hides retry when no handler is given; EmptyState shows its text', () => {
    render(
      <>
        <ErrorState title="Oops" message="Bad" />
        <EmptyState title="No notes yet" description="Add the first one." />
      </>,
    )
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
    expect(screen.getByText('No notes yet')).toBeInTheDocument()
  })
})

/** Test helper that exposes the toast API through buttons. */
function ToastTrigger() {
  const toast = useToast()
  return (
    <>
      <button type="button" onClick={() => toast.show('success', 'Note saved')}>
        success
      </button>
      <button type="button" onClick={() => toast.show('error', 'Save failed')}>
        error
      </button>
    </>
  )
}

describe('ToastProvider', () => {
  it('announces toasts politely and auto-dismisses them by tone', async () => {
    // Arrange
    vi.useFakeTimers()
    /** Advances fake time asynchronously so Motion's exit frames and microtasks also run. */
    const advance = (ms: number) => act(() => vi.advanceTimersByTimeAsync(ms))
    try {
      render(
        <ToastProvider>
          <ToastTrigger />
        </ToastProvider>,
      )
      const region = screen.getByRole('status', { name: 'Notifications' })

      // Act
      act(() => screen.getByRole('button', { name: 'success' }).click())
      act(() => screen.getByRole('button', { name: 'error' }).click())

      // Assert: both visible; success leaves after 4 s (+ a short exit), error stays until 7 s.
      expect(region).toHaveAttribute('aria-live', 'polite')
      expect(region).toHaveTextContent('Note saved')
      await advance(3900)
      expect(region).toHaveTextContent('Note saved')
      await advance(300)
      expect(region).not.toHaveTextContent('Note saved')
      expect(region).toHaveTextContent('Save failed')
      await advance(3000)
      expect(region).not.toHaveTextContent('Save failed')
    } finally {
      vi.useRealTimers()
    }
  })

  it('dismisses a toast with its close button', async () => {
    // Arrange
    render(
      <ToastProvider>
        <ToastTrigger />
      </ToastProvider>,
    )
    await userEvent.click(screen.getByRole('button', { name: 'success' }))

    // Act
    await userEvent.click(screen.getByRole('button', { name: 'Dismiss notification' }))

    // Assert
    expect(screen.queryByText('Note saved')).not.toBeInTheDocument()
  })

  it('useToast throws outside the provider', () => {
    vi.spyOn(console, 'error').mockImplementation(() => {})
    expect(() => render(<ToastTrigger />)).toThrow(/ToastProvider/)
  })
})
