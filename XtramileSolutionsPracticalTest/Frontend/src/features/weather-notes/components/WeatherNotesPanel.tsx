import { NotebookPen } from 'lucide-react'
import { Card } from '../../../components/Card.tsx'
import { Skeleton } from '../../../components/Skeleton.tsx'
import { EmptyState, ErrorState } from '../../../components/StatusMessage.tsx'
import type { SelectedLocation } from '../../locations/types.ts'
import { formatDateTime } from '../../weather/format.ts'
import { useWeatherNotes } from '../hooks.ts'
import { NoteForm } from './NoteForm.tsx'

/** Props for {@link WeatherNotesPanel}. */
export interface WeatherNotesPanelProps {
  readonly location: SelectedLocation
}

/**
 * Notes for the selected city: the entry form plus the saved list (newest first), with loading, empty and
 * error/retry states. Rendered only once a city is selected; a new city remounts it, which also clears the form.
 */
export function WeatherNotesPanel({ location }: WeatherNotesPanelProps) {
  const notes = useWeatherNotes(location)
  const items = notes.data ?? []

  return (
    <Card aria-labelledby="notes-heading">
      <h2 id="notes-heading" className="mb-4 text-lg font-semibold">
        Notes
      </h2>
      <NoteForm location={location} onCreated={notes.reload} />

      <div className="mt-6" aria-busy={notes.status === 'loading'}>
        {notes.status === 'loading' && items.length === 0 && (
          <div className="flex flex-col gap-2">
            <p className="sr-only">Loading notes…</p>
            <Skeleton className="h-14" />
            <Skeleton className="h-14" />
          </div>
        )}
        {notes.status === 'error' && <ErrorState title="Notes could not be loaded" message={notes.error?.message ?? ''} onRetry={notes.reload} />}
        {notes.status === 'success' && items.length === 0 && (
          <EmptyState
            icon={<NotebookPen aria-hidden="true" className="size-8 text-ink-muted" />}
            title="No notes yet"
            description={`Notes you save for ${location.cityName} will appear here.`}
          />
        )}
        {notes.status !== 'error' && items.length > 0 && (
          <ul aria-label={`Saved notes for ${location.cityName}`} className="flex flex-col gap-2">
            {items.map((note) => (
              <li key={note.id} className="rounded-xl bg-surface p-3">
                <p className="break-words whitespace-pre-wrap">{note.note}</p>
                <p className="mt-1 text-xs text-ink-muted">
                  <time dateTime={note.createdAtUtc}>{formatDateTime(note.createdAtUtc)}</time>
                </p>
              </li>
            ))}
          </ul>
        )}
      </div>
    </Card>
  )
}
