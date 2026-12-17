<script setup>
import { computed, onMounted } from 'vue'
import { RouterLink, RouterView, useRouter } from 'vue-router'
import { useAdminStore } from '../stores/admin'
import { useAuthStore } from '../stores/auth'
const admin = useAdminStore(), auth = useAuthStore(), router = useRouter()
const newOrders = computed(() => admin.orders.filter(o => o.status === 'Pending').length)
const nav = [
  { to: '/admin', label: 'Irányítópult', icon: 'bi-speedometer2', exact: true },
  { to: '/admin/rendelesek', label: 'Rendelések', icon: 'bi-receipt', badge: true },
  { to: '/admin/termekek', label: 'Termékek és készlet', icon: 'bi-box-seam' },
  { to: '/admin/kategoriak', label: 'Kategóriák és márkák', icon: 'bi-tags' },
  { to: '/admin/felhasznalok', label: 'Felhasználók', icon: 'bi-people' },
  { to: '/admin/kuponok', label: 'Kuponok', icon: 'bi-ticket-perforated' },
  { to: '/admin/beallitasok', label: 'Beállítások', icon: 'bi-gear' },
]
// Az új rendelések számlálója az oldalsávban
onMounted(() => admin.load(admin.loadOrders))
function logout() { auth.logout(); router.push('/admin/belepes') }
</script>

<template>
  <div class="adm">
    <aside class="adm-side">
      <RouterLink to="/admin" class="adm-brand"><span class="brand-mark">▦</span><span>MODEL<span>ZONE</span><small>admin</small></span></RouterLink>
      <nav class="adm-nav">
        <RouterLink v-for="n in nav" :key="n.to" :to="n.to" :exact-active-class="n.exact ? 'on' : ''" :active-class="n.exact ? '' : 'on'">
          <i class="bi" :class="n.icon" aria-hidden="true"></i><span>{{ n.label }}</span><b v-if="n.badge && newOrders" class="adm-count">{{ newOrders }}</b>
        </RouterLink>
      </nav>
      <div class="adm-side-foot">
        <RouterLink to="/"><i class="bi bi-shop" aria-hidden="true"></i> Vissza a webshopba</RouterLink>
      </div>
    </aside>
    <main class="adm-main"><RouterView /></main>
  </div>
</template>
