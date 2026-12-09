import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { deleteTrip, getTrip } from '../utils/api'
import TripMap from '../components/TripMap'
import DayTimeline from '../components/DayTimeline'
import ReplanBox from '../components/ReplanBox'
import TripTitle from '../components/TripTitle'
import { dayColor } from '../utils/dayColors'
import { formatDates } from '../utils/formatDates'
import styles from '../styles/TripPage.module.css'

function TripPage() {
  const { id } = useParams()                 // "/trips/7" → id = "7"
  const [trip, setTrip] = useState(null)     // null = still loading
  const [error, setError] = useState('')
  const navigate = useNavigate()
  const [confirming, setConfirming] = useState(false)  // true = "Delete? Yes / Cancel" is showing
  const [deleting, setDeleting] = useState(false)
  const [version, setVersion] = useState(0)   // +1 after each replan → the map is rebuilt and refits

  useEffect(() => {
    let ignore = false                       // same StrictMode guard as TripsPage
    setTrip(null)
    setError('')
    getTrip(id)
      .then((data) => { if (!ignore) setTrip(data) })
      .catch((err) => {
        if (ignore) return
        setError(err.status === 404 ? 'Trip not found.' : err.message)
      })
    return () => { ignore = true }
  }, [id])                                   // reload when the URL id changes

  async function handleDelete() {
    setDeleting(true)
    try {
      await deleteTrip(id)
      navigate('/trips', { replace: true })  // replace: "Back" won't return to a deleted trip
    } catch (err) {
      setError(err.message)
      setDeleting(false)
      setConfirming(false)
    }
  }

  function handleReplanned(newTrip) {
    setTrip(newTrip)
    setVersion((v) => v + 1)
  }

  if (error) return (
    <main className="page">
      <p className="error">{error}</p>
      <Link to="/trips">← Back to trips</Link>
    </main>
  )

  if (!trip) return <main className="page"><p>Loading trip…</p></main>

  // Each day's first stop number continues from the day before, like on the map
  let next = 1
  const firstNumbers = trip.days.map((day) => {
    const first = next
    next += day.stops.length
    return first
  })

  // The backend refuses to replan a trip that has started; hide the box instead of showing that error
  const today = new Date().toLocaleDateString('en-CA')   // "2026-12-01", same format as startDate
  const started = trip.startDate < today

  return (
    <main className="page">
      <Link to="/trips">← Back to trips</Link>

      <header className={styles.top}>
        <div>
          <TripTitle trip={trip} onRenamed={setTrip} />
          <p className={styles.meta}>
            {trip.city} · {formatDates(trip.startDate, trip.endDate)} · {trip.days.length} {trip.days.length === 1 ? 'day' : 'days'}
          </p>
        </div>

        {/* Two-step delete: the first click asks, the second one deletes */}
        {confirming ? (
          <div className={styles.confirm}>
            <span>Delete this trip?</span>
            <button className={`btn ${styles.danger}`} onClick={handleDelete} disabled={deleting}>
              {deleting ? 'Deleting…' : 'Yes, delete'}
            </button>
            <button className="btn btn-secondary" onClick={() => setConfirming(false)} disabled={deleting}>
              Cancel
            </button>
          </div>
        ) : (
          <button className="btn btn-secondary" onClick={() => setConfirming(true)}>
            Delete trip
          </button>
        )}
      </header>

      {!started && <ReplanBox tripId={trip.id} onReplanned={handleReplanned} />}

      <div className={styles.layout}>
        {/* A new key after a replan builds a fresh map, which fits itself to the new stops */}
        <TripMap key={version} trip={trip} />
        <div>
          {trip.days.map((day, i) => (
            <DayTimeline
              key={day.id ?? day.order}
              day={day}
              dayNumber={i + 1}
              color={dayColor(i)}
              firstNumber={firstNumbers[i]}
              currency={trip.localCurrency}
            />
          ))}
        </div>
      </div>
    </main>
  )
}

export default TripPage
