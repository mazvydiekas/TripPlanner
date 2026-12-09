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

// POST that answers with Server-Sent Events (/generate/stream and /replan/stream).
// Calls onProgress(message) for each "progress" event and returns the "result" event's data.
async function streamRequest(url, body, onProgress) {
  const response = await fetch(url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })

  // 400 / 404 arrive as normal JSON errors, before the stream starts
  if (!response.ok) {
    const data = await response.json().catch(() => null)
    const error = new Error(errorMessage(data))
    error.status = response.status
    throw error
  }

  // The body arrives in pieces; one event = "event: name\ndata: {json}\n\n"
  const reader = response.body.pipeThrough(new TextDecoderStream()).getReader()
  let buffer = ''

  while (true) {
    const { value, done } = await reader.read()
    if (done) break
    buffer += value

    // A piece can end in the middle of an event, so only handle the complete ones
    const events = buffer.split('\n\n')
    buffer = events.pop()   // the unfinished rest waits for the next piece

    for (const text of events) {
      const name = text.match(/^event: (.*)$/m)?.[1]
      const data = JSON.parse(text.match(/^data: (.*)$/m)?.[1] ?? 'null')

      if (name === 'progress') onProgress(data.message)
      if (name === 'result') return data
      if (name === 'error') {
        const error = new Error(errorMessage(data))   // same { title, detail } shape as normal errors
        error.status = data?.status
        throw error
      }
    }
  }

  throw new Error('The connection closed before the trip was ready.')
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
export const generateTrip = (prompt, onProgress) => streamRequest('/api/trips/generate/stream', { prompt }, onProgress)
export const replanTrip = (id, prompt, onProgress) => streamRequest(`/api/trips/${id}/replan/stream`, { prompt }, onProgress)
export const getPlaceDetails = (name, lat, lon) => request('GET', `/api/places/details?name=${encodeURIComponent(name)}&lat=${lat}&lon=${lon}`)
export const updateTrip = (id, trip) => request('PUT', `/api/trips/${id}`, trip)
