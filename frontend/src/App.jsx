import { useEffect, useState } from 'react'
import { getMe } from './api'
import AuthPage from './AuthPage'
import HomePage from './HomePage'

function App() {
  const [user, setUser] = useState(null)
  const [loading, setLoading] = useState(true)

  // On page load, ask the API who is logged in (401 means nobody).
  useEffect(() => {
    getMe()
      .then(setUser)
      .catch(() => setUser(null))
      .finally(() => setLoading(false))
  }, [])

  if (loading) return <main className="center">Loading…</main>

  return user
    ? <HomePage user={user} onLogout={() => setUser(null)} />
    : <AuthPage onLogin={setUser} />
}

export default App
