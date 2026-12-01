import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { getTrips } from './api'
import { useAuth } from './auth/AuthContext'
import styles from './TripsPage.module.css'

// "2026-12-05", "2026-12-07" → "5–7 Dec 2026"
// 'T00:00' makes it local time; a bare date string is read as UTC and can shift a day.
const dateFormat = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', year: 'numeric' })
function formatDates(start, end) {
  return dateFormat.formatRange(new Date(`${start}T00:00`), new Date(`${end}T00:00`))
}

function TripsPage() {
  const { user } = useAuth()
  const [trips, setTrips] = useState(null)   // null = still loading
  const [error, setError] = useState('')

  useEffect(() => {
    // StrictMode runs effects twice in dev; "ignore" drops the answer of the first run
    let ignore = false
    getTrips()
      .then((data) => { if (!ignore) setTrips(data) })
      .catch((err) => { if (!ignore) setError(err.message) })
    return () => { ignore = true }
  }, [])

  return (
    <main className="page">
      <div className={styles.top}>
        <h1 className={styles.title}>Your trips</h1>
        <Link to="/trips/new" className="btn">+ New trip</Link>
      </div>

      {error && <p className="error">{error}</p>}

      {!error && trips === null && <p>Loading trips…</p>}

      {trips?.length === 0 && (
        <div className={styles.empty}>
          <p>No trips yet, {user.firstName}.</p>
          <p>
            <Link to="/home">Let the AI plan one</Link> or{' '}
            <Link to="/trips/new">create one yourself</Link>.
          </p>
        </div>
      )}

      {trips?.length > 0 && (
        <ul className={styles.grid}>
          {trips.map((trip) => (
            <li key={trip.id}>
              {/* The whole card is the link */}
              <Link to={`/trips/${trip.id}`} className={styles.trip}>
                <h2>{trip.title}</h2>
                <p className={styles.city}>{trip.city}</p>
                <p className={styles.meta}>
                  {formatDates(trip.startDate, trip.endDate)} · {trip.dayCount} {trip.dayCount === 1 ? 'day' : 'days'}
                </p>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </main>
  )
}

export default TripsPage