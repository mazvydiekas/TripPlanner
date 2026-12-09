import { useEffect, useState } from 'react'
import { geocode } from '../utils/api'
import styles from '../styles/CitySearch.module.css'

// Text field that searches cities while you type and lists the matches below it.
// Picking one calls onSelect(city), city = { name, displayName, country, countryCode, latitude, longitude }.
// Typing again after a pick calls onSelect(null), so the parent knows there's no valid city anymore.
function CitySearch({ onSelect }) {
  const [text, setText] = useState('')
  const [open, setOpen] = useState(false)                       // list visible?
  const [found, setFound] = useState({ query: '', cities: [] })  // last answer + what it was for
  const [error, setError] = useState('')

  const query = text.trim()

  useEffect(() => {
    if (!open || query.length < 2) return   // the backend needs at least 2 characters

    let ignore = false
    // Wait until typing pauses for 300 ms: one request per pause, not one per key
    const timer = setTimeout(() => {
      geocode(query)
        .then((cities) => { if (!ignore) setFound({ query, cities }) })
        .catch((err) => { if (!ignore) setError(err.message) })
    }, 300)

    // Runs before the next search (or when the component goes away):
    // cancels the timer and drops an answer that arrives too late
    return () => {
      ignore = true
      clearTimeout(timer)
    }
  }, [query, open])

  function handleChange(e) {
    setText(e.target.value)
    setOpen(true)
    setError('')
    onSelect(null)
  }

  function pick(city) {
    setText(city.displayName)
    setOpen(false)
    onSelect(city)
  }

  // Only show the answer that belongs to the current text, never an older one
  const showList = open && query.length >= 2 && found.query === query

  return (
    <div className={styles.wrap}>
      <label>
        City
        <input
          value={text}
          onChange={handleChange}
          onKeyDown={(e) => { if (e.key === 'Escape') setOpen(false) }}
          placeholder="Start typing, e.g. Porto"
          autoComplete="off"
          required
        />
      </label>

      {error && <p className="error">{error}</p>}

      {showList && (
        <ul className={styles.list}>
          {found.cities.length === 0 && <li className={styles.none}>No cities found</li>}
          {found.cities.map((city) => (
            <li key={`${city.latitude},${city.longitude}`}>
              <button type="button" className={styles.option} onClick={() => pick(city)}>
                {city.displayName}
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

export default CitySearch