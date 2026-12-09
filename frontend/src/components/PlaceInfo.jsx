import { useEffect, useState } from 'react'
import { getPlaceDetails } from '../utils/api'
import styles from '../styles/PlaceInfo.module.css'

// Answers kept while the app is open, so opening the same place again doesn't call the API.
// "No article" is kept too (as null).
const cache = new Map()

function PlaceInfo({ stop }) {
  const key = `${stop.name}|${stop.latitude}|${stop.longitude}`
  const [details, setDetails] = useState(cache.get(key))  // undefined = loading, null = no article
  const [error, setError] = useState('')

  useEffect(() => {
    if (cache.has(key)) return             // already known, nothing to load

    let ignore = false                     // same StrictMode guard as TripPage
    getPlaceDetails(stop.name, stop.latitude, stop.longitude)
      .then((data) => {
        cache.set(key, data)
        if (!ignore) setDetails(data)
      })
      .catch((err) => {
        if (err.status === 404) {          // 404 = no Wikipedia article: a normal answer, not an error
          cache.set(key, null)
          if (!ignore) setDetails(null)
        } else if (!ignore) {
          setError(err.message)
        }
      })
    return () => { ignore = true }
  }, [key, stop.name, stop.latitude, stop.longitude])

  if (error) return <p className="error">{error}</p>
  if (details === undefined) return <p className={styles.muted}>Loading…</p>
  if (details === null) return <p className={styles.muted}>No Wikipedia article for this place.</p>

  return (
    <div className={styles.info}>
      {details.imageUrl && <img className={styles.image} src={details.imageUrl} alt={details.title} />}
      <p className={styles.description}>{details.description}</p>
      <a href={details.pageUrl} target="_blank" rel="noreferrer">Read on Wikipedia →</a>
    </div>
  )
}

export default PlaceInfo