import { Link, Navigate, Route, Routes } from 'react-router'
import { useAuth } from './auth/AuthContext'
import { GuestRoute, ProtectedRoute } from './auth/RouteGuards'
import AuthPage from './AuthPage'
import HomePage from './HomePage'

function App() {
  const { loading } = useAuth()

  // Wait for /api/auth/me first. Otherwise ProtectedRoute would see user = null
  // for a moment and send a logged-in user to /login on every refresh.
  if (loading) return <main className="center">Loading…</main>

  return (
    <Routes>
      <Route path="/" element={<Navigate to="/trips" replace />} />

      <Route element={<GuestRoute />}>
        {/* key: a different key makes React build a fresh AuthPage, so the form and error reset */}
        <Route path="/login" element={<AuthPage key="login" mode="login" />} />
        <Route path="/register" element={<AuthPage key="register" mode="register" />} />
      </Route>

      <Route element={<ProtectedRoute />}>
        <Route path="/trips" element={<HomePage />} />
      </Route>

      <Route path="*" element={
        <main className="center">
          <p>Page not found. <Link to="/">Go home</Link></p>
        </main>
      } />
    </Routes>
  )
}

export default App