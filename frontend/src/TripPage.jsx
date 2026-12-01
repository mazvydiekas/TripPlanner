import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { getTrip } from './api'
import TripMap from './components/TripMap'
import DayTimeline from './components/DayTimeline'
import { dayColor } from './dayColors'
import styles from './TripPage.module.css'

function TripPage() {
  const { id } = useParams()                 // "/trips/7" → id = "7"
  const [trip, setTrip] = useState(null)     // null = still loading
  const [error, setError] = useState('')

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

  return (
    <main className="page">
      <Link to="/trips">← Back to trips</Link>
      <h1>{trip.title}</h1>
      <p>{trip.city} · {trip.startDate} – {trip.endDate}</p>

      <div className={styles.layout}>
        <TripMap trip={trip} />
        <div>
          {trip.days.map((day, i) => (
            <DayTimeline
              key={day.id ?? day.order}
              day={day}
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