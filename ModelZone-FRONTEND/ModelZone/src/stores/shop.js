import { computed, ref, watch } from 'vue'
import { defineStore } from 'pinia'
import api from '../services/api'
import { mapCategory, mapProduct } from '../services/mappers'
import { useAuthStore } from './auth'
import { useUiStore } from './ui'

const CART_KEY = 'mz-cart'
const FAVORITES_KEY = 'mz-favorites'

function readJson(key, fallback) {
  try { const value = localStorage.getItem(key); return value ? JSON.parse(value) : fallback } catch { return fallback }
}

// A régi (szöveges azonosítós) mentések kiszűrése: a termékek azonosítója most szám.
const isId = value => Number.isInteger(value) && value > 0
const cleanCart = list => (Array.isArray(list) ? list : [])
  .filter(item => isId(item?.id) && Number.isInteger(item?.quantity) && item.quantity > 0)
  .map(item => ({ id: item.id, quantity: item.quantity }))

export const useShopStore = defineStore('shop', () => {
  const auth = useAuthStore()
  const ui = useUiStore()

  // ---- katalógus a backendből ----
  const catalog = ref([])
  const categories = ref([])
  const settings = ref({ shopName: 'MODELZONE', contactEmail: 'kapcsolat@modelzone.hu', shippingFee: 1990, freeShippingFrom: 30000 })
  const loading = ref(true)
  const loadError = ref('')

  const availableProducts = computed(() => catalog.value.filter(product => product.available))

  async function loadCatalog() {
    const { data } = await api.get('/Products')
    catalog.value = data.map(mapProduct)
  }
  async function loadCategories() {
    const { data } = await api.get('/Categories')
    categories.value = data.map(mapCategory)
  }
  async function loadSettings() {
    const { data } = await api.get('/Settings')
    settings.value = data
  }

  let loadedOnce = false
  async function loadShop() {
    // A "Betöltés..." felirat csak az első betöltéskor látszik, a későbbi frissítések csendben futnak.
    if (!loadedOnce) loading.value = true
    loadError.value = ''
    try {
      await Promise.all([loadCatalog(), loadCategories(), loadSettings()])
      loadedOnce = true
    } catch (error) {
      loadError.value = error.message
    } finally {
      loading.value = false
    }
  }

  // ---- kedvencek (csak ezen az eszközön, a böngészőben) ----
  const favorites = ref(readJson(FAVORITES_KEY, []).filter(isId))
  watch(favorites, value => localStorage.setItem(FAVORITES_KEY, JSON.stringify(value)), { deep: true })

  function toggleFavorite(id) {
    favorites.value = favorites.value.includes(id)
      ? favorites.value.filter(item => item !== id)
      : [...favorites.value, id]
  }

  // ---- kosár ----
  // Bejelentkezve a kosár a backendben van (CartController). Vendégként a böngészőben
  // tároljuk, és belépéskor átkerül a backendre.
  // Elem: { id: termékazonosító, quantity, itemId?: backend kosárelem-azonosító, name?, price? }
  const cart = ref(cleanCart(readJson(CART_KEY, [])))
  watch(cart, value => {
    if (!auth.isLoggedIn) localStorage.setItem(CART_KEY, JSON.stringify(value.map(({ id, quantity }) => ({ id, quantity }))))
  }, { deep: true })

  const cartCount = computed(() => cart.value.reduce((sum, item) => sum + item.quantity, 0))

  // A kosársorok: a backend kosárelemei (név, ár) kiegészítve a katalógus adataival (kép, készlet).
  const cartRows = computed(() => cart.value.map(item => {
    const product = catalog.value.find(p => p.id === item.id)
    return {
      ...item,
      product: product || null,
      name: product?.name || item.name || 'Ismeretlen termék',
      price: product?.price ?? item.price ?? 0,
      image: product?.image,
      stock: product?.stock ?? 0,
      orderable: Boolean(product?.available),
    }
  }))

  function applyServerCart(dto) {
    cart.value = (dto.items || []).map(item => ({ id: item.productId, quantity: item.quantity, itemId: item.id, name: item.productName, price: item.price }))
  }

  async function addToCart(id) {
    const product = catalog.value.find(item => item.id === id)
    if (!product) return
    try {
      if (auth.isLoggedIn) {
        const { data } = await api.post('/Cart/items', { productId: id, quantity: 1 })
        applyServerCart(data)
      } else {
        const existing = cart.value.find(item => item.id === id)
        if ((existing?.quantity || 0) + 1 > product.stock) {
          ui.notify(`A(z) ${product.name} termékből legfeljebb ${product.stock} db rendelhető.`, 'error')
          return
        }
        if (existing) existing.quantity += 1; else cart.value.push({ id, quantity: 1 })
      }
      ui.notify(`Kosárba tetted: ${product.name}`, 'success')
    } catch (error) {
      ui.notify(error.message, 'error')
    }
  }

  async function updateQuantity(id, amount) {
    const item = cart.value.find(entry => entry.id === id)
    if (!item) return
    const next = item.quantity + amount
    try {
      if (auth.isLoggedIn) {
        const { data } = next <= 0
          ? await api.delete(`/Cart/items/${item.itemId}`)
          : await api.put(`/Cart/items/${item.itemId}`, { quantity: next })
        applyServerCart(data)
      } else if (next <= 0) {
        cart.value = cart.value.filter(entry => entry.id !== id)
      } else {
        const product = catalog.value.find(p => p.id === id)
        if (product && next > product.stock) {
          ui.notify(`A(z) ${product.name} termékből legfeljebb ${product.stock} db rendelhető.`, 'error')
          return
        }
        item.quantity = next
      }
    } catch (error) {
      ui.notify(error.message, 'error')
    }
  }

  // Belépés után: a vendégkosár átkerül a backendre, majd a backendes kosarat használjuk.
  async function onLogin() {
    const warnings = []
    const guestItems = cleanCart(readJson(CART_KEY, []))
    for (const item of guestItems) {
      try { await api.post('/Cart/items', { productId: item.id, quantity: item.quantity }) } catch (error) { warnings.push(error.message) }
    }
    localStorage.removeItem(CART_KEY)
    try {
      const { data } = await api.get('/Cart')
      applyServerCart(data)
    } catch (error) {
      ui.notify(error.message, 'error')
    }
    if (warnings.length) ui.notify([...new Set(warnings)].join(' '), 'error')
  }

  // Kilépés után üres kosárral indulunk (a backendes kosár a fiókhoz tartozik, megmarad).
  function onLogout() {
    cart.value = []
  }

  // ---- pénztár ----
  // Becsült árak vendégeknek (kupon nélkül). Bejelentkezve a backend számolja a pontos összeget.
  function estimateQuote() {
    const subtotal = cartRows.value.reduce((sum, row) => sum + row.price * row.quantity, 0)
    const free = subtotal <= 0 || subtotal >= settings.value.freeShippingFrom
    const shipping = free ? 0 : settings.value.shippingFee
    return { subtotal, discount: 0, shipping, total: subtotal + shipping, couponCode: '', couponMessage: null }
  }

  async function fetchQuote(couponCode) {
    const { data } = await api.get('/Orders/quote', { params: couponCode ? { couponCode } : {} })
    return { subtotal: data.subtotal, discount: data.discount, shipping: data.shippingFee, total: data.total, couponCode: data.couponCode, couponMessage: data.couponMessage }
  }

  async function placeOrder(form) {
    const { data } = await api.post('/Orders', {
      confirmOrder: true,
      customerName: form.name,
      phone: form.phone,
      shippingAddress: form.address,
      shippingMethod: form.shipping,
      paymentMethod: form.payment,
      couponCode: form.coupon || null,
      note: form.note || null,
    })
    cart.value = []
    // A rendelés csökkentette a készletet, ezért frissítjük a katalógust.
    loadCatalog().catch(() => {})
    return data
  }

  return {
    catalog, availableProducts, categories, settings, loading, loadError,
    loadShop, loadCatalog, loadCategories, loadSettings,
    favorites, toggleFavorite,
    cart, cartRows, cartCount, addToCart, updateQuantity, onLogin, onLogout,
    estimateQuote, fetchQuote, placeOrder,
  }
})
