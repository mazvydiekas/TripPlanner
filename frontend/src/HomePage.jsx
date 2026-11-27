import { useState } from 'react'
import { Link } from 'react-router'
import styles from './HomePage.module.css'

// Clicking one fills the prompt box, so new users see what kind of text works
const examples = [
  'A weekend in Porto with museums and good food',
  'Three days in Vilnius on a small budget',
  'One day in Barcelona: beach in the morning, Gaudí in the afternoon',
]

function HomePage() {
  const [prompt, setPrompt] = useState('')

  function handleSubmit(e) {
    e.preventDefault()
    // C6: send the prompt to /api/trips/generate/stream and show live progress
    console.log('prompt:', prompt)
  }

  // Enter sends, Shift+Enter makes a new line
  function handleKeyDown(e) {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault()
      e.currentTarget.form.requestSubmit()   // runs handleSubmit, like clicking the button
    }
  }

  const tooShort = prompt.trim().length < 3   // the backend rejects prompts under 3 characters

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
            autoFocus
          />
          <button type="submit" className={styles.send} disabled={tooShort}>
            Plan it
          </button>
        </form>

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
      </section>
    </main>
  )
}

export default HomePage
