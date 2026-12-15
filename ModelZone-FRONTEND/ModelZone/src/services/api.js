import axios from 'axios'

// A backend (ASP.NET Core API) alapcíme. A .env fájlban felülírható: VITE_API_BASE_URL
export const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5175/api').replace(/\/+$/, '')
// A backend "gyökere": innen töltődnek be a feltöltött képek (/uploads/...)
export const API_ORIGIN = new URL(API_BASE_URL, window.location.origin).origin
export const TOKEN_KEY = 'mz-token'

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: { Accept: 'application/json' }
})

// Minden kéréshez hozzáadjuk a bejelentkezéskor kapott JWT tokent.
api.interceptors.request.use(config => {
  const token = localStorage.getItem(TOKEN_KEY)
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

// Ha a token lejárt vagy érvénytelen (401), az auth store kijelentkeztet.
let unauthorizedHandler = null
export function onUnauthorized(handler) { unauthorizedHandler = handler }

function messageFrom(error) {
  if (!error.response) return 'A szerver nem érhető el. Ellenőrizd, hogy a backend fut-e.'
  const { status, data } = error.response
  if (typeof data === 'string' && data.trim()) return data
  if (data?.message) return data.message
  // ASP.NET validációs hibák: { errors: { Mező: ['üzenet', ...] } }
  if (data?.errors && typeof data.errors === 'object') {
    const messages = Object.values(data.errors).flat().filter(Boolean)
    if (messages.length) return messages.join(' ')
  }
  if (status === 401) return 'Be kell jelentkezned.'
  if (status === 403) return 'Ehhez nincs jogosultságod.'
  if (status === 404) return 'A kért elem nem található.'
  return data?.title || error.message || 'Ismeretlen API-hiba.'
}

api.interceptors.response.use(
  response => response,
  error => {
    const hadToken = Boolean(error.config?.headers?.Authorization)
    if (error.response?.status === 401 && hadToken && unauthorizedHandler) unauthorizedHandler()
    const wrapped = new Error(messageFrom(error))
    wrapped.status = error.response?.status
    return Promise.reject(wrapped)
  }
)

// A backend által tárolt képek (/uploads/...) elé a backend címe kerül;
// a frontend saját képei (/images/...) és a teljes webcímek változatlanok maradnak.
export function assetUrl(path) {
  if (!path) return ''
  return path.startsWith('/uploads/') ? API_ORIGIN + path : path
}

export default api
