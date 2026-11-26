import { useAuth } from './auth/AuthContext'

// Placeholder until C3 (trips list). Logout lives in the header (AppLayout) now.
function HomePage() {
  const { user } = useAuth()

  return (
    <main className="page">
      <div className="card">
        <h1>Welcome, {user.firstName}! 👋</h1>
        <p>Your trips will appear here.</p>
      </div>
    </main>
  )
}

export default HomePage
