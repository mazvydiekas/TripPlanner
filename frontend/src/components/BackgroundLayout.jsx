import { cities } from '../data/cities'
import styles from './BackgroundLayout.module.css'

// Shared background for the app: starry wallpaper (on <body>, see index.css),
// a dark band with city photos scrolling right → left, and the page content on top.
// Used once in App.jsx around all routes, so the band keeps scrolling when the page changes.
function BackgroundLayout({ children }) {
  // The list twice in a row: when the first copy has scrolled out, the second sits
  // exactly where the first started, and the animation restarts without a visible jump.
  const photos = [...cities, ...cities]

  return (
    <>
      {/* Decorative only: hidden from screen readers and never catches clicks */}
      <div className={styles.band} aria-hidden="true">
        <div className={styles.track}>
          {photos.map((city, i) => (
            <img key={`${city.name}-${i}`} className={styles.photo} src={city.src} alt="" />
          ))}
        </div>
      </div>

      <div className={styles.content}>{children}</div>
    </>
  )
}

export default BackgroundLayout
