import { logout } from './api'

function HomePage({ user, onLogout }) {
  async function handleLogout() {
    try {
      await logout()
    } finally {
      onLogout()
    }
  }

  return (
    <main className="center">
      <div className="card">
        <h1>Hello, {user.firstName}! 👋</h1>
        <p>You are logged in as <strong>{user.username}</strong>.</p>
        <button onClick={handleLogout}>Log out</button>
      </div>
    </main>
  )
}

export default HomePage
