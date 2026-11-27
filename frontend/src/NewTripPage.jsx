import { useState } from 'react'
import { Link } from 'react-router'
import CitySearch from './components/CitySearch'

function NewTripPage() {
  const [city, setCity] = useState(null)

  return (
    <main className="page">
      <p><Link to="/trips">← Back to your trips</Link></p>
      <h1>New trip</h1>
      <div style={{ maxWidth: 480 }}>
        <CitySearch onSelect={setCity} />
      </div>
      <pre>{JSON.stringify(city, null, 2)}</pre>
    </main>
  )
}

export default NewTripPage