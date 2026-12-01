import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { getTrip } from './api'
import TripMap from './components/TripMap'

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

  return (
    <main className="page">
      <Link to="/trips">← Back to trips</Link>
      <h1>{trip.title}</h1>
      <p>{trip.city} · {trip.startDate} – {trip.endDate}</p>
      <TripMap trip={trip} />

      {trip.days.map((day) => (
        <section key={day.id ?? day.order}>
          <h2>Day {day.order + 1} · {day.date}</h2>
          {day.weatherSummary && <p>{day.weatherSummary}</p>}
          {day.stops.length === 0
            ? <p>No stops yet.</p>
            : <ol>{day.stops.map((s) => <li key={s.id ?? s.order}>{s.startTime} {s.name}</li>)}</ol>}
        </section>
      ))}
    </main>
  )
}

export default TripPage