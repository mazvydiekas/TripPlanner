import { useState } from 'react'
import { updateTrip } from '../utils/api'
import styles from '../styles/TripTitle.module.css'

// The trip's title with a ✎ button that turns it into a text field.
// Enter / Save saves, Esc / Cancel goes back without saving.
function TripTitle({ trip, onRenamed }) {
  const [editing, setEditing] = useState(false)
  const [draft, setDraft] = useState('')       // text in the field while editing
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')

  function startEditing() {
    setDraft(trip.title)
    setError('')
    setEditing(true)
  }

  async function handleSubmit(e) {
    e.preventDefault()                          // a form submit would reload the page
    const title = draft.trim()

    if (!title) {
      setError('Title cannot be empty.')
      return
    }
    if (title === trip.title) {                 // nothing changed → no request
      setEditing(false)
      return
    }

    setSaving(true)
    try {
      // PUT replaces the whole trip, so the current days are sent along unchanged
      const updated = await updateTrip(trip.id, { title, days: trip.days })
      onRenamed(updated)
      setEditing(false)
    } catch (err) {
      setError(err.message)
    } finally {
      setSaving(false)
    }
  }

  if (!editing) return (
    <div className={styles.row}>
      <h1 className={styles.title}>{trip.title}</h1>
      <button type="button" className={styles.edit} onClick={startEditing} aria-label="Rename trip" title="Rename trip">
        ✎
      </button>
    </div>
  )

  return (
    <form className={styles.form} onSubmit={handleSubmit}>
      <input
        className={styles.input}
        value={draft}
        onChange={(e) => setDraft(e.target.value)}
        onKeyDown={(e) => { if (e.key === 'Escape') setEditing(false) }}
        maxLength={200}
        autoFocus
        disabled={saving}
        aria-label="Trip title"
      />
      <button className="btn" disabled={saving}>{saving ? 'Saving…' : 'Save'}</button>
      <button type="button" className="btn btn-secondary" onClick={() => setEditing(false)} disabled={saving}>
        Cancel
      </button>
      {error && <p className={`error ${styles.error}`}>{error}</p>}
    </form>
  )
}

export default TripTitle
