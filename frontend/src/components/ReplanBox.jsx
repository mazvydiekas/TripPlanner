import { useState } from 'react'
import { replanTrip } from '../utils/api'
import ProgressSteps from './ProgressSteps'
import styles from '../styles/ReplanBox.module.css'

// "Change this trip" box: sends the request to the agent and hands the new trip to the page
function ReplanBox({ tripId, onReplanned }) {
  const [prompt, setPrompt] = useState('')
  const [working, setWorking] = useState(false)
  const [steps, setSteps] = useState([])
  const [reply, setReply] = useState('')   // agent's summary of what it changed, or why it didn't
  const [error, setError] = useState('')

  const tooShort = prompt.trim().length < 3

  async function handleSubmit(e) {
    e.preventDefault()
    if (tooShort || working) return

    setWorking(true)
    setSteps([])
    setReply('')
    setError('')

    try {
      const result = await replanTrip(tripId, prompt.trim(), (message) =>
        setSteps((old) => [...old, message])
      )
      setReply(result.message)
      if (result.trip) {            // null = the agent didn't change the trip
        onReplanned(result.trip)
        setPrompt('')
      }
    } catch (err) {
      setError(err.message)
    }
    setWorking(false)
  }

  // Enter sends, Shift+Enter makes a new line (same as the home page)
  function handleKeyDown(e) {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault()
      e.currentTarget.form.requestSubmit()
    }
  }

  return (
    <section className={styles.box}>
      <form onSubmit={handleSubmit}>
        <label className={styles.label} htmlFor="replan">Change this trip</label>
        <div className={styles.row}>
          <textarea
            id="replan"
            className={styles.prompt}
            value={prompt}
            onChange={(e) => setPrompt(e.target.value)}
            onKeyDown={handleKeyDown}
            placeholder="Swap the museum on day 1 for a park…"
            rows={2}
            maxLength={2000}
            disabled={working}
          />
          <button type="submit" className="btn" disabled={tooShort || working}>
            {working ? 'Updating…' : 'Update trip'}
          </button>
        </div>
      </form>

      {working && <ProgressSteps steps={steps} />}
      {reply && <p className={styles.reply}>{reply}</p>}
      {error && <p className="error">{error}</p>}
    </section>
  )
}

export default ReplanBox
