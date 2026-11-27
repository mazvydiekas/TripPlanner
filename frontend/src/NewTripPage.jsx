import { Link } from 'react-router'

function NewTripPage() {
  return (
    <main className="page">
      <p><Link to="/trips">← Back to your trips</Link></p>
      <h1>New trip</h1>
      <p>The form comes here (Step 3).</p>
    </main>
  )
}

export default NewTripPage