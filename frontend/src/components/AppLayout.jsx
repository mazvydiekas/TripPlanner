import { Link, NavLink, Outlet } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import styles from '../styles/AppLayout.module.css'

// Frame for every logged-in page: header on top, the page itself where <Outlet /> is.
// Used in App.jsx as a layout route (a route without a path) inside ProtectedRoute.
function AppLayout() {
  const { user, logout } = useAuth()

  // NavLink tells us if its link is the current page → highlight it
  const navClass = ({ isActive }) => (isActive ? `${styles.link} ${styles.active}` : styles.link)

  return (
    // Full-height column: header on top, the page panel (.page, flex: 1) fills the rest
    <div className={styles.frame}>
      <header className={styles.header}>
        <div className={styles.inner}>
          <Link to="/home" className={styles.logo}>TripPlanner</Link>

          <nav className={styles.nav}>
            <NavLink to="/home" className={navClass}>Plan a trip</NavLink>
            <NavLink to="/trips" className={navClass}>My trips</NavLink>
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
    </div>
  )
}

export default AppLayout