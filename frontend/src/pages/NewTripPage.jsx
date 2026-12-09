import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { createTrip } from '../utils/api'
import CitySearch from '../components/CitySearch'
import styles from '../styles/NewTripPage.module.css'

const MAX_DAYS = 30   // same limit as TripService.MaxTripDays in the backend

// Today as "YYYY-MM-DD" in the user's time zone (the Swedish locale happens to write dates exactly like that)
const today = () => new Date().toLocaleDateString('sv-SE')

// Both strings are parsed as midnight UTC, so the difference is a whole number of days
const dayCount = (start, end) => (Date.parse(end) - Date.parse(start)) / 86_400_000 + 1

function NewTripPage() {
  const navigate = useNavigate()
  const [city, setCity] = useState(null)      // set only by picking from the list
  const [title, setTitle] = useState('')
  const [startDate, setStartDate] = useState('')
  const [endDate, setEndDate] = useState('')
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  function handleStartChange(e) {
    const value = e.target.value
    setStartDate(value)
    // "YYYY-MM-DD" strings sort like dates, so < works
    if (endDate && endDate < value) setEndDate('')
  }

  async function handleSubmit(e) {
    e.preventDefault()   // the browser has already checked required / min on the inputs

    if (!city) {
      setError('Pick a city from the list.')
      return
    }
    if (dayCount(startDate, endDate) > MAX_DAYS) {
      setError(`A trip can be at most ${MAX_DAYS} days long.`)
      return
    }

    setSaving(true)
    setError('')
    try {
      const created = await createTrip({
        title: title.trim() || `Trip to ${city.name}`,
        city: city.name,
        latitude: city.latitude,
        longitude: city.longitude,
        startDate,
        endDate,
      })
      navigate(`/trips/${created.id}`)   // POST returns the saved trip, with its new id
    } catch (err) {
      setError(err.message)
      setSaving(false)
    }
  }

  return (
    <main className="page">
      <p><Link to="/trips">← Back to your trips</Link></p>

      <form className={styles.form} onSubmit={handleSubmit}>
        <h1>New trip</h1>

        <CitySearch onSelect={setCity} />

        <label>
          <span>Title <span className={styles.optional}>(optional)</span></span>
          <input
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            placeholder={city ? `Trip to ${city.name}` : 'Trip to …'}
            maxLength={200}
          />
        </label>

        <div className={styles.dates}>
          <label>
            Start date
            <input type="date" value={startDate} onChange={handleStartChange} min={today()} required />
          </label>
          <label>
            End date
            <input
              type="date"
              value={endDate}
              onChange={(e) => setEndDate(e.target.value)}
              min={startDate || today()}
              required
            />
          </label>
        </div>

        {error && <p className="error">{error}</p>}

        <button type="submit" disabled={saving}>
          {saving ? 'Creating…' : 'Create trip'}
        </button>
      </form>
    </main>
  )
}

export default NewTripPage