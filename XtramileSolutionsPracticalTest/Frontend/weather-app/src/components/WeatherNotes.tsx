import { useEffect, useState, type FormEvent } from "react";
import { getErrorMessage } from "../api/apiClient";
import { createWeatherNote, getWeatherNotes } from "../api/weatherApi";
import type { WeatherNoteDto } from "../types";

interface WeatherNotesProps {
  cityId: string;
  cityName: string;
}

interface Feedback {
  type: "success" | "error";
  text: string;
}

const maxNoteLength = 500;

export function WeatherNotes({ cityId, cityName }: WeatherNotesProps) {
  const [notes, setNotes] = useState<WeatherNoteDto[]>([]);
  const [noteText, setNoteText] = useState("");
  const [isSaving, setIsSaving] = useState(false);
  const [feedback, setFeedback] = useState<Feedback | null>(null);

  useEffect(() => {
    const controller = new AbortController();

    getWeatherNotes(cityId, controller.signal)
      .then(setNotes)
      .catch((error) => {
        if (!controller.signal.aborted) {
          setFeedback({ type: "error", text: getErrorMessage(error) });
        }
      });

    return () => controller.abort();
  }, [cityId]);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setIsSaving(true);
    setFeedback(null);

    try {
      const created = await createWeatherNote(cityId, noteText.trim());
      setNotes((current) => [created, ...current]);
      setNoteText("");
      setFeedback({ type: "success", text: "Note saved." });
    } catch (error) {
      setFeedback({ type: "error", text: getErrorMessage(error) });
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <section className="card">
      <h2>Notes for {cityName}</h2>

      <form className="note-form" onSubmit={handleSubmit}>
        <textarea
          value={noteText}
          onChange={(event) => setNoteText(event.target.value)}
          placeholder="e.g. Heavy rain in the afternoon"
          maxLength={maxNoteLength}
          rows={3}
          required
        />
        <div className="note-form-footer">
          <span className="hint">
            {noteText.length}/{maxNoteLength}
          </span>
          <button type="submit" disabled={isSaving || noteText.trim() === ""}>
            {isSaving ? "Saving…" : "Save note"}
          </button>
        </div>
      </form>

      {feedback && (
        <p className={`message ${feedback.type}`} role={feedback.type === "error" ? "alert" : "status"}>
          {feedback.text}
        </p>
      )}

      {notes.length === 0 ? (
        <p className="hint">No notes yet.</p>
      ) : (
        <ul className="note-list">
          {notes.map((note) => (
            <li key={note.id}>
              <p>{note.note}</p>
              <time dateTime={note.createdAtUtc}>{new Date(note.createdAtUtc).toLocaleString()}</time>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
