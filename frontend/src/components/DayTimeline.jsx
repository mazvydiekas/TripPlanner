import styles from '../styles/DayTimeline.module.css'
import { useState } from 'react'
import PlaceInfo from './PlaceInfo'

// "2026-12-03" → "Thu 3 Dec". Adding T00:00 makes it local midnight;
// a bare date string counts as UTC and can show the previous day.
const dateFormat = new Intl.DateTimeFormat(undefined, { weekday: 'short', day: 'numeric', month: 'short' })
const formatDate = (iso) => dateFormat.format(new Date(`${iso}T00:00`))

// "09:30:00" → "09:30"
const formatTime = (t) => t.slice(0, 5)

// 90 → "1 h 30 min", 60 → "1 h", 45 → "45 min"
function formatDuration(minutes) {
  const h = Math.floor(minutes / 60)
  const m = minutes % 60
  if (h && m) return `${h} h ${m} min`
  return h ? `${h} h` : `${m} min`
}

function DayTimeline({ day, dayNumber, color, firstNumber, currency }) {
  const [openStop, setOpenStop] = useState(null)   // key of the stop whose info is showing (one at a time)
  const money = new Intl.NumberFormat(undefined, { style: 'currency', currency: currency || 'EUR' })

  return (
    // --day-color is a CSS variable that only this day's section can use
    <section className={styles.day} style={{ '--day-color': color }}>
      <header className={styles.header}>
        <span className={styles.dot} />
        <h2>Day {dayNumber}</h2>
        <span className={styles.date}>{formatDate(day.date)}</span>
      </header>

      {day.weatherSummary && <p className={styles.weather}>{day.weatherSummary}</p>}

      {day.stops.length === 0 ? (
        <p className={styles.empty}>No stops yet.</p>
      ) : (
        <ol className={styles.stops}>
          {day.stops.map((s, i) => {
            const key = s.id ?? s.order
            const open = openStop === key
            return (
              <li key={key} className={styles.stop}>
                <span className={styles.number}>{firstNumber + i}</span>
                <div className={styles.body}>
                  <div className={styles.time}>
                    {formatTime(s.startTime)} · {formatDuration(s.durationMinutes)}
                  </div>
                  <h3>{s.name}</h3>
                  <div className={styles.tags}>
                    <span className={styles.category}>{s.category}</span>
                    {s.estimatedCost != null && <span>{money.format(s.estimatedCost)}</span>}
                  </div>
                  {s.note && <p className={styles.note}>{s.note}</p>}

                  {/* Clicking again closes it; opening another stop closes this one */}
                  <button
                    type="button"
                    className={styles.more}
                    aria-expanded={open}
                    onClick={() => setOpenStop(open ? null : key)}
                  >
                    {open ? 'Hide info ▴' : 'About this place ▾'}
                  </button>
                  {open && <PlaceInfo stop={s} />}
                </div>
              </li>
            )
          })}
        </ol>
      )}
    </section>
  )
}

export default DayTimeline