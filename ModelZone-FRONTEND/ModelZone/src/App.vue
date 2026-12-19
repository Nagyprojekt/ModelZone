<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { storeToRefs } from 'pinia'
import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router'
import { useShopStore } from './stores/shop'
import { useAuthStore } from './stores/auth'
import { useUiStore } from './stores/ui'
import { money } from './constants'

const shop = useShopStore()
const auth = useAuthStore()
const ui = useUiStore()
const { favorites, catalog, cart, cartCount, availableProducts, settings, loading, loadError } = storeToRefs(shop)
const { user } = storeToRefs(auth)
const { notice } = storeToRefs(ui)
const route = useRoute()
const router = useRouter()
const isAdminArea = computed(() => route.path.startsWith('/admin'))
const search = ref('')
const accountOpen = ref(false)
const filteredProducts = computed(() => availableProducts.value.filter(product => product.name.toLowerCase().includes(search.value.toLowerCase())))

function logout() {
  auth.logout()
  accountOpen.value = false
  if (route.path === '/fiok') router.push('/')
}

onMounted(async () => {
  await auth.init()        // a mentett munkamenet ellenőrzése a backendnél
  await shop.loadShop()    // termékek, kategóriák, beállítások
  if (auth.isLoggedIn) await shop.onLogin()
})

// Belépéskor a vendégkosár átkerül a backendre, kilépéskor kiürül a megjelenített kosár.
watch(() => auth.isLoggedIn, (loggedIn, wasLoggedIn) => {
  if (loggedIn && !wasLoggedIn) shop.onLogin()
  if (!loggedIn && wasLoggedIn) shop.onLogout()
})

// Ha az admin munkamenete megszűnik (lejárt token, kijelentkezés), az admin oldalról kiléptetjük.
watch(() => auth.isAdmin && auth.isLoggedIn, isAdmin => {
  if (!isAdmin && route.path.startsWith('/admin') && route.path !== '/admin/belepes') router.push('/admin/belepes')
})

// Az adminban végzett módosítások (készlet, árak) után a bolt friss adatokat mutasson.
watch(isAdminArea, (inAdmin, wasInAdmin) => {
  if (wasInAdmin && !inAdmin) shop.loadShop()
})
</script>

<template>
  <RouterView v-if="isAdminArea" />
  <div v-else class="app-shell">
    <header class="site-header">
      <RouterLink to="/" class="brand" aria-label="MODELZONE főoldal"><img src="/ModelZone Logo.png" alt="MODELZONE" class="brand-logo" /></RouterLink>
      <div class="search-wrap"><span class="search-icon">⌕</span><input v-model="search" placeholder="Keresés termékek között..." aria-label="Termékek keresése" /><div v-if="search" class="search-results"><RouterLink v-for="p in filteredProducts" :key="p.id" :to="`/termek/${p.id}`" @click="search = ''">{{ p.name }} <small>{{ money(p.price) }}</small></RouterLink><p v-if="!filteredProducts.length">Nincs találat.</p></div></div>
      <nav class="header-actions">
        <RouterLink to="/kedvencek" class="icon-link" aria-label="Kedvencek" title="Kedvencek"><i class="bi bi-heart" aria-hidden="true"></i></RouterLink>
        <div class="account-area"><button class="icon-link" @click="accountOpen = !accountOpen" aria-label="Fiók" title="Fiók"><i class="bi bi-person-circle" aria-hidden="true"></i></button><div v-if="accountOpen" class="dropdown"><template v-if="user"><strong>{{ user.name }}</strong><RouterLink to="/fiok" @click="accountOpen = false">Fiókom</RouterLink><button @click="logout">Kijelentkezés</button></template><template v-else><RouterLink to="/belepes" @click="accountOpen = false">Bejelentkezés</RouterLink><RouterLink to="/belepes?auth=register" @click="accountOpen = false">Regisztráció</RouterLink></template><RouterLink v-if="auth.isAdmin" to="/admin" class="admin-demo-link" @click="accountOpen = false">Admin felület</RouterLink></div></div>
        <RouterLink v-if="!user" to="/belepes?auth=register" class="register-button">Regisztráció</RouterLink>
        <RouterLink to="/kosar" class="cart-link" aria-label="Kosár" title="Kosár"><i class="bi bi-cart3" aria-hidden="true"></i><span>{{ cartCount }}</span></RouterLink>
      </nav>
    </header>
    <main>
      <div v-if="loadError" class="api-banner" role="alert">
        <span>A bolt adatai nem tölthetők be: {{ loadError }}</span>
        <button class="outline-button" @click="shop.loadShop()">Újrapróbálom</button>
      </div>
      <RouterView :products="availableProducts" :all-products="catalog" :favorites="favorites" :cart="cart" :user="user" @toggle-favorite="shop.toggleFavorite" @add-to-cart="shop.addToCart" @update-quantity="shop.updateQuantity" />
    </main>
    <footer class="site-footer"><span>© 2026 {{ settings.shopName || 'MODELZONE' }}. Minden jog fenntartva.</span><a :href="`mailto:${settings.contactEmail}`">Kapcsolat <b>✉</b></a></footer>
  </div>
  <div v-if="notice" class="mz-toast" :class="notice.type" role="status" @click="ui.clear()">{{ notice.text }}</div>
</template>
