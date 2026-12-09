import { MapContainer, TileLayer, Marker, Popup, Polyline } from 'react-leaflet'
import L from 'leaflet'
import 'leaflet/dist/leaflet.css'
import { dayColor } from '../utils/dayColors'
import styles from '../styles/TripMap.module.css'

// Numbered marker in its day's colour
const numberIcon = (n, color) => L.divIcon({
  className: styles.marker,
  html: `<span style="background:${color}">${n}</span>`,
  iconSize: [28, 28],
  iconAnchor: [14, 14],
})

function TripMap({ trip }) {
  // Give every stop its day's colour and a running number across the whole trip
  let n = 0
  const days = trip.days.map((day, i) => ({
    color: dayColor(i),
    stops: day.stops.map((s) => ({ ...s, number: ++n })),
  }))
  const allStops = days.flatMap((d) => d.stops)

  // With stops: zoom so they all fit. Without: show the city centre.
  const view = allStops.length > 0
    ? { bounds: allStops.map((s) => [s.latitude, s.longitude]), boundsOptions: { padding: [40, 40], maxZoom: 15 } }
    : { center: [trip.latitude, trip.longitude], zoom: 13 }

  return (
    <MapContainer {...view} className={styles.map}>
      <TileLayer
        attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors &copy; <a href="https://carto.com/attributions">CARTO</a>'
        url={`https://{s}.basemaps.cartocdn.com/light_all/{z}/{x}/{y}{r}.png?key=${import.meta.env.VITE_CARTO_KEY}`}
      />

      {/* One line per day, joining its stops in visiting order */}
      {days.map((d, i) => d.stops.length > 1 && (
        <Polyline
          key={i}
          positions={d.stops.map((s) => [s.latitude, s.longitude])}
          pathOptions={{ color: d.color, weight: 4, opacity: 0.8, dashArray: '6 8' }}
        />
      ))}

      {allStops.map((s) => (
        <Marker key={s.id ?? s.number} position={[s.latitude, s.longitude]} icon={numberIcon(s.number, dayColorOf(days, s))}>
          <Popup>{s.startTime} · {s.name}</Popup>
        </Marker>
      ))}
    </MapContainer>
  )
}

// Find the colour of the day that a stop belongs to
const dayColorOf = (days, stop) => days.find((d) => d.stops.includes(stop)).color

export default TripMap