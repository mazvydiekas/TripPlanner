import { MapContainer, TileLayer, Marker, Popup } from 'react-leaflet'
import L from 'leaflet'
import 'leaflet/dist/leaflet.css'
import styles from './TripMap.module.css'

// Numbered marker made from plain HTML. This also avoids Leaflet's default
// marker images, which don't load correctly when Vite bundles the app.
const numberIcon = (n) => L.divIcon({
  className: styles.marker,
  html: `<span>${n}</span>`,
  iconSize: [28, 28],
  iconAnchor: [14, 14],
})

function TripMap({ trip }) {
  // Number every stop of the trip in order: day 1 stops first, then day 2, …
  const stops = trip.days.flatMap((day) => day.stops)

  return (
    <MapContainer center={[trip.latitude, trip.longitude]} zoom={13} className={styles.map}>
      <TileLayer
        attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
      />
      {stops.map((s, i) => (
        <Marker key={s.id ?? i} position={[s.latitude, s.longitude]} icon={numberIcon(i + 1)}>
          <Popup>{s.startTime} · {s.name}</Popup>
        </Marker>
      ))}
    </MapContainer>
  )
}

export default TripMap