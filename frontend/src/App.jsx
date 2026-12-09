import { Link, Route, Routes } from 'react-router'
import { useAuth } from './auth/AuthContext'
import { GuestRoute, ProtectedRoute } from './auth/RouteGuards'
import AppLayout from './components/AppLayout'
import BackgroundLayout from './components/BackgroundLayout'
import AuthPage from './pages/AuthPage'
import TripsPage from './pages/TripsPage'
import LandingPage from './pages/LandingPage'
import HomePage from './pages/HomePage'
import NewTripPage from './pages/NewTripPage'
import TripPage from './pages/TripPage'

function App() {
  const { loading } = useAuth()

  return (
    // Around everything (also the loading screen), so the city band is built once
    // and keeps scrolling when the page changes
    <BackgroundLayout>
      {/* Wait for /api/auth/me first. Otherwise ProtectedRoute would see user = null
          for a moment and send a logged-in user to /login on every refresh. */}
      {loading ? (
        <main className="center">Loading…</main>
      ) : (
        <Routes>
          <Route element={<GuestRoute />}>
            <Route path="/" element={<LandingPage />} />
            {/* key: a different key makes React build a fresh AuthPage, so the form and error reset */}
            <Route path="/login" element={<AuthPage key="login" mode="login" />} />
            <Route path="/register" element={<AuthPage key="register" mode="register" />} />
          </Route>

          {/* ProtectedRoute checks the login first, then AppLayout draws the header,
              then the page itself. New logged-in pages go inside the AppLayout route. */}
          <Route element={<ProtectedRoute />}>
            <Route element={<AppLayout />}>
              <Route path="/home" element={<HomePage />} />
              <Route path="/trips" element={<TripsPage />} />
              <Route path="/trips/new" element={<NewTripPage />} />
              <Route path="/trips/:id" element={<TripPage />} />
            </Route>
          </Route>

          <Route path="*" element={
            <main className="center">
              <p className="card">Page not found. <Link to="/">Go home</Link></p>
            </main>
          } />
        </Routes>
      )}
    </BackgroundLayout>
  )
}

export default App
