import { useAuth } from './auth/AuthContext'

function HomePage() {
  const { user, logout } = useAuth()

  return (
    <main className="center">
      <div className="card">
        <h1>Hello, {user.firstName}! 👋</h1>
        <p>You are logged in as <strong>{user.username}</strong>.</p>
        <button onClick={logout}>Log out</button>
      </div>
    </main>
  )
}

export default HomePage