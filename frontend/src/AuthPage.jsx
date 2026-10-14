import { useState } from 'react'
import { login, register } from './api'

const emptyForm = { firstName: '', lastName: '', username: '', password: '' }

function AuthPage({ onLogin }) {
  const [mode, setMode] = useState('login')
  const [form, setForm] = useState(emptyForm)
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  const isRegister = mode === 'register'

  const update = (field) => (e) => setForm({ ...form, [field]: e.target.value })

  const switchMode = () => {
    setMode(isRegister ? 'login' : 'register')
    setError('')
  }

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')
    setSubmitting(true)
    try {
      const user = isRegister
        ? await register(form)
        : await login(form.username, form.password)
      onLogin(user)
    } catch (err) {
      setError(err.message)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <main className="center">
      <form className="card" onSubmit={handleSubmit}>
        <h1>TripPlanner</h1>
        <h2>{isRegister ? 'Create an account' : 'Log in'}</h2>

        {isRegister && (
          <>
            <label>
              First name
              <input value={form.firstName} onChange={update('firstName')} required maxLength={100} />
            </label>
            <label>
              Last name
              <input value={form.lastName} onChange={update('lastName')} required maxLength={100} />
            </label>
          </>
        )}

        <label>
          Username
          <input value={form.username} onChange={update('username')} required autoComplete="username" />
        </label>
        <label>
          Password
          <input
            type="password"
            value={form.password}
            onChange={update('password')}
            required
            minLength={isRegister ? 8 : undefined}
            autoComplete={isRegister ? 'new-password' : 'current-password'}
          />
        </label>

        {error && <p className="error">{error}</p>}

        <button type="submit" disabled={submitting}>
          {submitting ? 'Please wait…' : isRegister ? 'Register' : 'Log in'}
        </button>

        <p className="switch">
          {isRegister ? 'Already have an account?' : "Don't have an account?"}{' '}
          <button type="button" className="link" onClick={switchMode}>
            {isRegister ? 'Log in' : 'Register'}
          </button>
        </p>
      </form>
    </main>
  )
}

export default AuthPage
