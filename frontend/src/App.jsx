import { useAuth } from './auth/AuthContext'
import AuthPage from './AuthPage'
import HomePage from './HomePage'

function App() {
  const { user, loading } = useAuth()

  if (loading) return <main className="center">Loading…</main>

  return user ? <HomePage /> : <AuthPage />
}

export default App
