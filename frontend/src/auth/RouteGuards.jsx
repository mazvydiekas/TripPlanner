import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from './AuthContext'

// Wraps pages that need a logged-in user.
// <Outlet /> = "render the child route here".
export function ProtectedRoute() {
  const { user } = useAuth()
  const location = useLocation()

  // Remember where the user wanted to go, so login can send them back there
  if (!user) return <Navigate to="/login" replace state={{ from: location }} /> // message that user wanted a protected route

  return <Outlet />
}

// Wraps /login and /register: a logged-in user has nothing to do there.
// This also handles the redirect right after a successful login: user changes → this re-renders → Navigate.
export function GuestRoute() {
  const { user } = useAuth()
  const location = useLocation()

  if (user) return <Navigate to={location.state?.from?.pathname ?? '/home'} replace />

  return <Outlet />
}

// replace swaps out the current history entry instead of adding one. Without it, pressing Back after a redirect would bounce you straight into the redirect again.