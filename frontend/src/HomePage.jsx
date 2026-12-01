import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { generateTrip } from './api'
import styles from './HomePage.module.css'

// Clicking one fills the prompt box, so new users see what kind of text works
const examples = [
  'A weekend in Porto with museums and good food',
  'Three days in Vilnius on a small budget',
  'One day in Barcelona: beach in the morning, Gaudí in the afternoon',
]

function HomePage() {
  const navigate = useNavigate()
  const [prompt, setPrompt] = useState('')
  const [working, setWorking] = useState(false)   // true while the agent is planning
  const [steps, setSteps] = useState([])          // progress messages so far
  const [reply, setReply] = useState('')          // agent's answer when it made no trip
  const [error, setError] = useState('')

  const tooShort = prompt.trim().length < 3   // the backend rejects prompts under 3 characters

  async function handleSubmit(e) {
    e.preventDefault()
    if (tooShort || working) return          // Enter also lands here, so check again

    setWorking(true)
    setSteps([])
    setReply('')
    setError('')

    try {
      const result = await generateTrip(prompt.trim(), (message) =>
        setSteps((old) => [...old, message])   // add each new step to the list
      )
      if (result.trip) {
        navigate(`/trips/${result.trip.id}`)   // saved → open it
        return
      }
      setReply(result.message)                 // e.g. the agent refused an off-topic prompt
    } catch (err) {
      setError(err.message)
    }
    setWorking(false)
  }

  // Enter sends, Shift+Enter makes a new line
  function handleKeyDown(e) {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault()
      e.currentTarget.form.requestSubmit()   // runs handleSubmit, like clicking the button
    }
  }

  return (
    <main className="page">
      <section className={styles.hero}>
        <p className={styles.kicker}>Where to next?</p>
        <h1 className={styles.title}>Plan your trip</h1>

        <form className={styles.form} onSubmit={handleSubmit}>
          <textarea
            className={styles.prompt}
            value={prompt}
            onChange={(e) => setPrompt(e.target.value)}
            onKeyDown={handleKeyDown}
            placeholder="Two days in Porto next weekend: museums, lunch and a viewpoint…"
            rows={2}
            maxLength={2000}
            aria-label="Describe your trip"
            disabled={working}
            autoFocus
          />
          <button type="submit" className={styles.send} disabled={tooShort || working}>
            {working ? 'Planning…' : 'Plan it'}
          </button>
        </form>

        {/* Live progress: finished steps get a tick, the last one pulses */}
        {working && (
          <ol className={styles.steps} aria-live="polite">
            {steps.length === 0 && <li className={`${styles.step} ${styles.current}`}>Starting…</li>}
            {steps.map((text, i) => (
              <li key={i} className={`${styles.step} ${i === steps.length - 1 ? styles.current : ''}`}>
                {text}
              </li>
            ))}
          </ol>
        )}

        {reply && <p className={styles.reply}>{reply}</p>}
        {error && <p className="error">{error}</p>}

        {!working && (
          <>
            <div className={styles.examples}>
              {examples.map((text) => (
                <button
                  key={text}
                  type="button"
                  className={`btn-secondary ${styles.example}`}
                  onClick={() => setPrompt(text)}
                >
                  {text}
                </button>
              ))}
            </div>

            <p className={styles.more}>Or open one of <Link to="/trips">your trips</Link>.</p>
          </>
        )}
      </section>
    </main>
  )
}

export default HomePage