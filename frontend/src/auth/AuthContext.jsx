// Every component is the app will be able to see the login user
// no need to pass the user as props

import { createContext, useContext, useEffect, useState } from 'react'
import * as api from '../utils/api'

const AuthContext = createContext(null) // chanell for data

// Holds the logged-in user for the whole app.
// user: null = nobody logged in; loading: true until /api/auth/me has answered.
export function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  const [loading, setLoading] = useState(true)

  // On page load, ask the API who is logged in (the cookie is sent automatically; 401 = nobody).
  useEffect(() => {
    api.getMe() // fetch the currently authenticated user's profile data 
      .then(setUser)
      .catch(() => setUser(null))
      .finally(() => setLoading(false))
  }, [])

  async function login(username, password) {
    setUser(await api.login(username, password))
  }

  async function register(form) {
    setUser(await api.register(form))
  }

  async function logout() {
    try {
      await api.logout()
    } finally {
      setUser(null)   // log out locally even if the request failed
    }
  }

  return (
    <AuthContext value={{ user, loading, login, register, logout }}>
      {children}
    </AuthContext>
  )
}

// Any component: const { user, logout } = useAuth()
export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>')
  return context
}