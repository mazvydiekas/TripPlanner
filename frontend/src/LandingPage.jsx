import { Link } from 'react-router'
import styles from './LandingPage.module.css'

// What a visitor who isn't logged in sees at "/".
// Logged-in users never get here: "/" sits inside GuestRoute, which sends them to /trips.
const features = [
  { title: 'Say it in your own words', text: '"Two days in Porto, museums and good food"' },
  { title: 'Real places and weather', text: 'Places, forecasts and walking routes come from live data' },
  { title: 'Change anything', text: 'Move stops by hand or ask the planner to adjust the plan' },
]

function LandingPage() {
  return (
    <main className="center">
      <section className={styles.hero}>
        <p className={styles.eyebrow}>AI trip planner for city breaks</p>

        <h1 className={styles.title}>Plan your next city trip in minutes</h1>

        <p className={styles.lead}>
          Tell TripPlanner where you're going and what you enjoy. It finds places,
          checks the weather and builds a day-by-day plan on a map.
        </p>

        <div className={styles.actions}>
          {/* Links, not buttons: they go to another page. They're only styled like buttons. */}
          <Link to="/register" className={styles.primary}>Get started</Link>
          <Link to="/login" className={styles.secondary}>Log in</Link>
        </div>

        <ul className={styles.features}>
          {features.map((f) => (
            <li key={f.title}>
              <strong>{f.title}</strong>
              <span>{f.text}</span>
            </li>
          ))}
        </ul>
      </section>
    </main>
  )
}

export default LandingPage