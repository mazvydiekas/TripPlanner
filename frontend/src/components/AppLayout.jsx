import { Link, NavLink, Outlet } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import styles from './AppLayout.module.css'

// Frame for every logged-in page: header on top, the page itself where <Outlet /> is.
// Used in App.jsx as a layout route (a route without a path) inside ProtectedRoute.
function AppLayout() {
  const { user, logout } = useAuth()

  // NavLink tells us if its link is the current page → highlight it
  const navClass = ({ isActive }) => (isActive ? `${styles.link} ${styles.active}` : styles.link)

  return (
    <>
      <header className={styles.header}>
        <div className={styles.inner}>
          <Link to="/trips" className={styles.logo}>TripPlanner</Link>

          <nav className={styles.nav}>
            <NavLink to="/trips" className={navClass}>My trips</NavLink>
            {/* C6 will add: <NavLink to="/generate">Plan with AI</NavLink> */}
          </nav>

          <div className={styles.user}>
            <span className={styles.name}>Hi, {user.firstName}</span>
            <button className={`btn-secondary ${styles.logout}`} onClick={logout}>
              Log out
            </button>
          </div>
        </div>
      </header>

      <Outlet />
    </>
  )
}

export default AppLayout