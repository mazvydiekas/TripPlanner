// All calls use relative URLs, so the Vite proxy forwards them to the API
// and the browser sends the auth cookie automatically.
async function request(method, url, body) {
  const response = await fetch(url, {
    method : method,
    headers: body ? { 'Content-Type': 'application/json' } : undefined, // passing undefined to fetch is same as leaving option out
    body: body ? JSON.stringify(body) : undefined,
  })

  if (response.status === 204) return null

  const data = await response.json().catch(() => null)

  if (!response.ok) {
    const error = new Error(errorMessage(data))
    error.status = response.status
    throw error
  }

  return data
}

// Backend errors come in two shapes:
// - our exceptions:     { title, detail }
// - model validation:   { title, errors: { Field: ["message", ...] } }
function errorMessage(data) {
  if (data?.errors) return Object.values(data.errors).flat().join(' ')
  return data?.detail ?? data?.title ?? 'Something went wrong.'
}

export const getMe = () => request('GET', '/api/auth/me')
export const login = (username, password) => request('POST', '/api/auth/login', { username, password })
export const register = (user) => request('POST', '/api/auth/register', user)
export const logout = () => request('POST', '/api/auth/logout')
export const getTrips = () => request('GET', '/api/trips')
export const geocode = (text) => request('GET', `/api/places/geocode?text=${encodeURIComponent(text)}`)
export const createTrip = (trip) => request('POST', '/api/trips', trip)
export const getTrip = (id) => request('GET', `/api/trips/${id}`)
export const deleteTrip = (id) => request('DELETE', `/api/trips/${id}`)