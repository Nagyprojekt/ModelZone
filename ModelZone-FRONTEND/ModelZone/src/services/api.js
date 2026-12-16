
import axios from 'axios'

// Backend API címe a .env fájlból
const configuredApiUrl = import.meta.env.VITE_API_BASE_URL

if (!configuredApiUrl) {
  throw new Error('Hiányzik a VITE_API_BASE_URL beállítás a .env fájlból.')
}

export const API_BASE_URL = configuredApiUrl.replace(/\/+$/, '')

// A backend gyökércíme a feltöltött képekhez
export const API_ORIGIN = new URL(API_BASE_URL, window.location.origin).origin

export const TOKEN_KEY = 'mz-token'

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    Accept: 'application/json'
  }
})

// JWT token hozzáadása minden kéréshez
api.interceptors.request.use(config => {
  const token = localStorage.getItem(TOKEN_KEY)

  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }

  return config
})

// Jogosulatlan hozzáférés kezelése
let unauthorizedHandler = null

export function onUnauthorized(handler) {
  unauthorizedHandler = handler
}

function messageFrom(error) {
  if (!error.response) {
    return 'A szerver nem érhető el. Ellenőrizd, hogy a backend fut-e.'
  }

  const { status, data } = error.response

  if (typeof data === 'string' && data.trim()) {
    return data
  }

  if (data?.message) {
    return data.message
  }

  if (data?.errors && typeof data.errors === 'object') {
    const messages = Object.values(data.errors)
      .flat()
      .filter(Boolean)

    if (messages.length) {
      return messages.join(' ')
    }
  }

  if (status === 401) return 'Be kell jelentkezned.'
  if (status === 403) return 'Ehhez nincs jogosultságod.'
  if (status === 404) return 'A kért elem nem található.'

  return data?.title || error.message || 'Ismeretlen API-hiba.'
}

// API válaszok és hibák kezelése
api.interceptors.response.use(
  response => response,
  error => {
    const hadToken = Boolean(error.config?.headers?.Authorization)

    if (
      error.response?.status === 401 &&
      hadToken &&
      unauthorizedHandler
    ) {
      unauthorizedHandler()
    }

    const wrapped = new Error(messageFrom(error))
    wrapped.status = error.response?.status

    return Promise.reject(wrapped)
  }
)

// Képek elérési útjának összeállítása
export function assetUrl(path) {
  if (!path) return ''

  if (path.startsWith('/uploads/')) {
    return API_ORIGIN + path
  }

  return path
}

export default api
