import { Send } from 'lucide-react'
import { useId, useState, type FormEvent } from 'react'
import { Button } from '../../../components/Button.tsx'
import { useToast } from '../../../components/toast/useToast.ts'
import type { SelectedLocation } from '../../locations/types.ts'
import { useCreateNote } from '../hooks.ts'
import { MAX_NOTE_LENGTH } from '../types.ts'

/** Props for {@link NoteForm}. */
export interface NoteFormProps {
  readonly location: SelectedLocation
  /** Called after a successful save so the list can refresh. */
  readonly onCreated: () => void
}

/**
 * Note entry for the selected city (assessment workflow step 4).
 *
 * Validates on submit (required after trimming, at most {@link MAX_NOTE_LENGTH} characters) before any request; shows
 * backend field errors (e.g. an unknown city) under the textarea; prevents duplicate submits; reports the outcome with
 * a toast. The text is kept when saving fails so nothing the user typed is lost.
 */
export function NoteForm({ location, onCreated }: NoteFormProps) {
  const id = useId()
  const errorId = `${id}-error`
  const counterId = `${id}-counter`
  const [text, setText] = useState('')
  const [fieldError, setFieldError] = useState<string | undefined>(undefined)
  const { submitting, submit } = useCreateNote()
  const toast = useToast()

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const note = text.trim()
    if (note === '') {
      setFieldError('Please write a note before saving.')
      return
    }
    if (note.length > MAX_NOTE_LENGTH) {
      setFieldError(`Notes can be at most ${MAX_NOTE_LENGTH} characters.`)
      return
    }

    setFieldError(undefined)
    const result = await submit({ countryCode: location.countryCode, cityName: location.cityName, note })
    if (result === undefined) return // duplicate submit or canceled

    if (result.ok) {
      setText('')
      toast.show('success', `Note saved for ${location.cityName}.`)
      onCreated()
      return
    }

    const serverFieldError = Object.values(result.error.fieldErrors).flat()[0]
    if (serverFieldError !== undefined) setFieldError(serverFieldError)
    toast.show('error', `The note was not saved. ${result.error.message}`)
  }

  const remaining = MAX_NOTE_LENGTH - text.trim().length

  return (
    <form noValidate onSubmit={(event) => void handleSubmit(event)} className="flex flex-col gap-2">
      <label htmlFor={id} className="text-sm font-medium text-ink-muted">
        Add a note for {location.cityName}
      </label>
      <textarea
        id={id}
        value={text}
        onChange={(event) => {
          setText(event.target.value)
          if (fieldError !== undefined) setFieldError(undefined)
        }}
        rows={3}
        aria-invalid={fieldError !== undefined}
        aria-describedby={fieldError === undefined ? counterId : `${errorId} ${counterId}`}
        placeholder="e.g. Bring an umbrella this afternoon"
        className="min-h-24 w-full resize-y rounded-xl border border-surface-border bg-surface px-4 py-3 text-base text-ink placeholder:text-ink-muted/70 aria-invalid:border-danger"
      />
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="text-sm">
          {fieldError !== undefined && (
            <p id={errorId} className="text-danger">
              {fieldError}
            </p>
          )}
          <p id={counterId} className={remaining < 0 ? 'text-danger' : 'text-xs text-ink-muted'}>
            {remaining} characters left
          </p>
        </div>
        <Button type="submit" loading={submitting} icon={<Send aria-hidden="true" className="size-4" />}>
          {submitting ? 'Saving…' : 'Save note'}
        </Button>
      </div>
    </form>
  )
}
