import { render, screen, waitFor } from '@testing-library/react'
import { afterAll, beforeAll, describe, expect, it, vi } from 'vitest'
import { App } from './App.tsx'
import { getEnvironment } from './config/environment.ts'
import { mockApi, type MockApi } from './test/mockApi.ts'

/*
 * Kept in its own file on purpose: Motion reads `matchMedia('(prefers-reduced-motion)')` once per module instance,
 * and Vitest isolates modules per file, so this OS preference cannot leak into other tests.
 */

let api: MockApi

beforeAll(() => {
  // Arrange: the operating system asks for reduced motion.
  vi.stubGlobal(
    'matchMedia',
    vi.fn<(query: string) => MediaQueryList>((query) => ({
      matches: query.includes('prefers-reduced-motion'),
      media: query,
      onchange: null,
      addEventListener: vi.fn<MediaQueryList['addEventListener']>(),
      removeEventListener: vi.fn<MediaQueryList['removeEventListener']>(),
      addListener: vi.fn<MediaQueryList['addListener']>(),
      removeListener: vi.fn<MediaQueryList['removeListener']>(),
      dispatchEvent: vi.fn<MediaQueryList['dispatchEvent']>(() => true),
    })),
  )
  api = mockApi(() => ({ status: 200, data: [] }))
})

afterAll(() => {
  api.restore()
  vi.unstubAllGlobals()
})

describe('App with the OS reduced-motion preference', () => {
  it('follows the user setting through MotionConfig and renders no decorative animation', async () => {
    // Act
    const { container } = render(<App environment={getEnvironment()} />)

    // Assert: the app is fully usable and the backdrop runs in reduced mode.
    await waitFor(() => expect(screen.getByLabelText('Country')).toBeEnabled())
    expect(container.querySelector('[data-theme]')).toHaveAttribute('data-motion', 'reduced')
    expect(container.querySelectorAll('[data-ambient]')).toHaveLength(0)
  })
})
