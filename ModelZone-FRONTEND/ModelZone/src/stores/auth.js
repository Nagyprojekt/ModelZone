import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import api, { TOKEN_KEY, onUnauthorized } from '../services/api'
import { useUiStore } from './ui'

const PROFILE_KEY = 'mz-profile'

// A bemutató verzió régi, böngészőben tárolt mintaadatai: az adatok mostantól a backend
// adatbázisában vannak, ezért ezeket egyszer kitakarítjuk.
const LEGACY_KEYS = ['mz-user', 'mz-users', 'mz-orders', 'mz-coupons', 'mz-settings', 'mz-admin-products-demo', 'mz-admin-clean-v2']

function readJson(key, fallback) {
  try { const value = localStorage.getItem(key); return value ? JSON.parse(value) : fallback } catch { return fallback }
}

// A JWT "exp" mezője (másodperc) alapján megmondja, lejárt-e a token.
function tokenExpired(token) {
  try {
    const part = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
    const bytes = Uint8Array.from(atob(part.padEnd(Math.ceil(part.length / 4) * 4, '=')), c => c.charCodeAt(0))
    const payload = JSON.parse(new TextDecoder().decode(bytes))
    return typeof payload.exp === 'number' && payload.exp * 1000 <= Date.now()
  } catch {
    return true
  }
}

export const useAuthStore = defineStore('auth', () => {
  LEGACY_KEYS.forEach(key => localStorage.removeItem(key))
  sessionStorage.removeItem('mz-admin')

  const token = ref(localStorage.getItem(TOKEN_KEY) || '')
  const user = ref(readJson(PROFILE_KEY, null)) // { id, name, email, roles }
  const busy = ref(false)

  const isLoggedIn = computed(() => Boolean(token.value && user.value))
  const isAdmin = computed(() => Boolean(user.value?.roles?.includes('Admin')))

  function saveSession(newToken, profile) {
    token.value = newToken || ''
    user.value = profile || null
    if (newToken) localStorage.setItem(TOKEN_KEY, newToken); else localStorage.removeItem(TOKEN_KEY)
    if (profile) localStorage.setItem(PROFILE_KEY, JSON.stringify(profile)); else localStorage.removeItem(PROFILE_KEY)
  }

  function logout() {
    saveSession('', null)
  }

  async function fetchProfile() {
    const { data } = await api.get('/Auth/me')
    user.value = data
    localStorage.setItem(PROFILE_KEY, JSON.stringify(data))
    return data
  }

  async function startSession(newToken) {
    // Az új token már a következő kérésben kell, ezért előbb elmentjük.
    token.value = newToken
    localStorage.setItem(TOKEN_KEY, newToken)
    try {
      await fetchProfile()
    } catch (error) {
      logout()
      throw error
    }
  }

  async function login(email, password) {
    busy.value = true
    try {
      const { data } = await api.post('/Auth/login', { email: email.trim(), password })
      await startSession(data.token)
    } finally { busy.value = false }
  }

  async function register(fullName, email, password) {
    busy.value = true
    try {
      const { data } = await api.post('/Auth/register', { fullName: fullName.trim(), email: email.trim(), password })
      await startSession(data.token)
    } finally { busy.value = false }
  }

  async function changeEmail(newEmail, currentPassword) {
    const { data } = await api.put('/Auth/change-email', { newEmail: newEmail.trim(), currentPassword })
    await startSession(data.token) // az e-mail-cím a tokenben is benne van, ezért új tokent kapunk
  }

  async function changePassword(currentPassword, newPassword) {
    await api.put('/Auth/change-password', { currentPassword, newPassword })
  }

  // Az alkalmazás indulásakor: a mentett munkamenet ellenőrzése a backendnél.
  async function init() {
    if (!token.value) return
    if (tokenExpired(token.value)) { logout(); return }
    try {
      await fetchProfile()
    } catch (error) {
      if (error.status === 401) logout() // tiltott fiók vagy érvénytelen token
      // Hálózati hibánál a mentett profil marad, nem léptetjük ki a felhasználót.
    }
  }

  // Lejárt vagy érvénytelen token esetén (401) a kérések automatikusan kijelentkeztetnek.
  onUnauthorized(() => {
    if (!token.value) return
    logout()
    useUiStore().notify('A munkamenet lejárt, jelentkezz be újra.', 'error')
  })

  return { token, user, busy, isLoggedIn, isAdmin, login, register, logout, init, fetchProfile, changeEmail, changePassword }
})
