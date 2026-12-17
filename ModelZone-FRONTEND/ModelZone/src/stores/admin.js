import { ref } from 'vue'
import { defineStore } from 'pinia'
import api from '../services/api'
import { mapCategory, mapCoupon, mapOrder, mapProduct, mapUser, toProductBody } from '../services/mappers'
import { useShopStore } from './shop'
import { useUiStore } from './ui'

export const useAdminStore = defineStore('admin', () => {
  const ui = useUiStore()
  const shop = useShopStore()

  const orders = ref([])
  const users = ref([])
  const coupons = ref([])
  const products = ref([])   // az admin a kikapcsolt termékeket is látja
  const brands = ref([])
  const categories = ref([])
  const settings = ref({ shopName: '', contactEmail: '', shippingFee: 0, freeShippingFrom: 0 })
  const loading = ref(false)

  // Lefuttat egy műveletet, a hibát (backend üzenet) felugró üzenetként mutatja.
  async function run(action, successMessage) {
    try {
      const result = await action()
      if (successMessage) ui.notify(successMessage, 'success')
      return result === undefined ? true : result
    } catch (error) {
      ui.notify(error.message, 'error')
      return false
    }
  }

  // ---- betöltések ----
  async function loadOrders() { const { data } = await api.get('/Orders/all'); orders.value = data.map(mapOrder) }
  async function loadUsers() { const { data } = await api.get('/admin/users'); users.value = data.map(mapUser) }
  async function loadCoupons() { const { data } = await api.get('/Coupons'); coupons.value = data.map(mapCoupon) }
  async function loadProducts() { const { data } = await api.get('/Products'); products.value = data.map(mapProduct) }
  async function loadBrands() { const { data } = await api.get('/Brands'); brands.value = data }
  async function loadCategories() { const { data } = await api.get('/Categories'); categories.value = data.map(mapCategory) }
  async function loadSettings() { const { data } = await api.get('/Settings'); settings.value = data }

  // Egy oldal adatainak betöltése; a hibát megjeleníti.
  async function load(...loaders) {
    loading.value = true
    await run(() => Promise.all(loaders.map(loader => loader())))
    loading.value = false
  }

  // ---- termékek ----
  async function saveProduct(form, imageFile) {
    return run(async () => {
      let imageUrl = form.imageUrl || ''
      if (imageFile) {
        const body = new FormData()
        body.append('file', imageFile)
        const { data } = await api.post('/Uploads/product-image', body)
        imageUrl = data.url
      }
      const payload = toProductBody({ ...form, imageUrl })
      if (form.id) await api.put(`/Products/${form.id}`, payload)
      else await api.post('/Products', payload)
      await loadProducts()
      shop.loadCatalog().catch(() => {})
    }, form.id ? 'A termék módosítva.' : 'A termék létrehozva.')
  }

  async function toggleProduct(product) {
    return run(async () => {
      await api.put(`/Products/${product.id}`, toProductBody({ ...product, isAvailable: !product.isAvailable }))
      await loadProducts()
      shop.loadCatalog().catch(() => {})
    })
  }

  async function deleteProduct(id) {
    return run(async () => {
      await api.delete(`/Products/${id}`)
      await loadProducts()
      shop.loadCatalog().catch(() => {})
    }, 'A termék törölve.')
  }

  // ---- kategóriák és márkák ----
  async function saveCategory(form) {
    return run(async () => {
      const body = { id: form.id || 0, name: form.name.trim(), description: (form.description || '').trim(), isFeatured: Boolean(form.isFeatured) }
      if (form.id) await api.put(`/Categories/${form.id}`, body); else await api.post('/Categories', body)
      await loadCategories()
      shop.loadCategories().catch(() => {})
    }, form.id ? 'A kategória módosítva.' : 'A kategória létrehozva.')
  }
  // A főoldal "Legnépszerűbb kategóriák" részében való megjelenés be-/kikapcsolása (legfeljebb 2 lehet)
  async function toggleCategoryFeatured(category) {
    return run(async () => {
      await api.put(`/Categories/${category.id}`, { id: category.id, name: category.name, description: category.description || '', isFeatured: !category.isFeatured })
      await loadCategories()
      shop.loadCategories().catch(() => {})
    }, category.isFeatured ? 'A kategória lekerült a főoldalról.' : 'A kategória megjelenik a főoldalon.')
  }
  async function deleteCategory(id) {
    return run(async () => {
      await api.delete(`/Categories/${id}`)
      await loadCategories()
      shop.loadCategories().catch(() => {})
    }, 'A kategória törölve.')
  }
  async function saveBrand(form) {
    return run(async () => {
      const body = { id: form.id || 0, name: form.name.trim(), description: (form.description || '').trim() }
      if (form.id) await api.put(`/Brands/${form.id}`, body); else await api.post('/Brands', body)
      await loadBrands()
    }, form.id ? 'A márka módosítva.' : 'A márka létrehozva.')
  }
  async function deleteBrand(id) {
    return run(async () => {
      await api.delete(`/Brands/${id}`)
      await loadBrands()
    }, 'A márka törölve.')
  }

  // ---- rendelések ----
  async function setOrderStatus(id, status) {
    return run(async () => {
      await api.put(`/Orders/${id}/status`, { status })
      // Lemondáskor a készlet visszakerül, ezért a termékeket is frissítjük.
      await Promise.all([loadOrders(), loadProducts()])
    })
  }
  async function deleteOrder(id) {
    return run(async () => {
      await api.delete(`/Orders/${id}`)
      await loadOrders()
    }, 'A rendelés törölve.')
  }

  // ---- felhasználók ----
  async function setUserBanned(id, isBanned) {
    return run(async () => {
      await api.put(`/admin/users/${id}/status`, { isBanned })
      await loadUsers()
    }, isBanned ? 'A felhasználó tiltva.' : 'A felhasználó újra beléphet.')
  }
  async function deleteUser(id) {
    return run(async () => {
      await api.delete(`/admin/users/${id}`)
      await loadUsers()
    }, 'A felhasználó törölve.')
  }

  // ---- kuponok ----
  async function addCoupon(code, type, value) {
    return run(async () => {
      await api.post('/Coupons', { code, type, value })
      await loadCoupons()
    }, 'A kupon létrehozva.')
  }
  async function toggleCoupon(coupon) {
    return run(async () => {
      await api.put(`/Coupons/${coupon.id}`, { isActive: !coupon.active })
      await loadCoupons()
    })
  }
  async function deleteCoupon(id) {
    return run(async () => {
      await api.delete(`/Coupons/${id}`)
      await loadCoupons()
    }, 'A kupon törölve.')
  }

  // ---- beállítások ----
  async function saveSettings() {
    return run(async () => {
      const { data } = await api.put('/Settings', {
        shopName: settings.value.shopName,
        contactEmail: settings.value.contactEmail,
        shippingFee: Number(settings.value.shippingFee),
        freeShippingFrom: Number(settings.value.freeShippingFrom),
      })
      settings.value = data
      shop.loadSettings().catch(() => {})
    }, 'A beállítások mentve.')
  }

  return {
    orders, users, coupons, products, brands, categories, settings, loading,
    load, loadOrders, loadUsers, loadCoupons, loadProducts, loadBrands, loadCategories, loadSettings,
    saveProduct, toggleProduct, deleteProduct,
    saveCategory, toggleCategoryFeatured, deleteCategory, saveBrand, deleteBrand,
    setOrderStatus, deleteOrder, setUserBanned, deleteUser,
    addCoupon, toggleCoupon, deleteCoupon, saveSettings,
  }
})
