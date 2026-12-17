<script setup>
import { computed, onMounted } from 'vue'
import { storeToRefs } from 'pinia'
import { RouterLink } from 'vue-router'
import { useAdminStore } from '../../stores/admin'
import { STATUSES, statusClass, money } from '../../constants'
const admin = useAdminStore()
const { orders, users, products } = storeToRefs(admin)
onMounted(() => admin.load(admin.loadOrders, admin.loadUsers, admin.loadProducts))
const valid = computed(() => orders.value.filter(o => o.status !== 'Cancelled'))
const revenue = computed(() => valid.value.reduce((s, o) => s + o.total, 0))
const newCount = computed(() => orders.value.filter(o => o.status === 'Pending').length)
const lowStock = computed(() => products.value.filter(p => p.stock <= 3))
const week = computed(() => Array.from({ length: 7 }, (_, i) => {
  const d = new Date(); d.setDate(d.getDate() - (6 - i))
  return { label: d.toLocaleDateString('hu-HU', { weekday: 'short' }), sum: valid.value.filter(o => new Date(o.date).toDateString() === d.toDateString()).reduce((s, o) => s + o.total, 0) }
}))
const peak = computed(() => Math.max(1, ...week.value.map(d => d.sum)))
const top = computed(() => {
  const m = {}
  valid.value.forEach(o => o.items.forEach(i => { m[i.name] = (m[i.name] || 0) + i.quantity }))
  return Object.entries(m).sort((a, b) => b[1] - a[1]).slice(0, 4)
})
const recent = computed(() => [...orders.value].sort((a, b) => b.date.localeCompare(a.date)).slice(0, 5))
</script>
<template>
  <header class="adm-head"><h1>Irányítópult</h1></header>
  <div class="adm-kpis">
    <div><small>Bevétel (lemondott nélkül)</small><strong>{{ money(revenue) }}</strong></div>
    <div><small>Rendelések</small><strong>{{ orders.length }}</strong></div>
    <RouterLink to="/admin/rendelesek" class="hot"><small>Új, feldolgozásra vár</small><strong>{{ newCount }}</strong></RouterLink>
    <div><small>Regisztrált felhasználó</small><strong>{{ users.length }}</strong></div>
  </div>
  <div class="adm-cols">
    <section class="adm-card"><h2>Bevétel az elmúlt 7 napban</h2>
      <div class="adm-bars"><div v-for="d in week" :key="d.label"><i :style="{ height: Math.max(3, d.sum / peak * 100) + '%' }" :title="money(d.sum)"></i><small>{{ d.label }}</small></div></div>
    </section>
    <section class="adm-card"><h2>Legkelendőbb termékek</h2>
      <ol class="adm-list"><li v-for="[name, qty] in top" :key="name"><span>{{ name }}</span><b>{{ qty }} db</b></li></ol>
      <p v-if="!top.length" class="muted-copy">Még nincs eladás.</p>
    </section>
  </div>
  <div class="adm-cols">
    <section class="adm-card"><h2>Legutóbbi rendelések</h2>
      <table class="adm-table"><tbody>
        <tr v-for="o in recent" :key="o.id"><td><b>{{ o.code }}</b></td><td>{{ o.customer.name }}</td><td>{{ money(o.total) }}</td><td><span class="flag" :class="statusClass(o.status)">{{ STATUSES[o.status] }}</span></td></tr>
      </tbody></table>
      <p v-if="!recent.length" class="muted-copy">Még nincs rendelés.</p>
      <RouterLink to="/admin/rendelesek" class="adm-link">Összes rendelés</RouterLink>
    </section>
    <section class="adm-card"><h2>Kevés készlet</h2>
      <ul class="adm-list"><li v-for="p in lowStock" :key="p.id"><span>{{ p.name }}</span><b :class="{ bad: p.stock === 0 }">{{ p.stock }} db</b></li></ul>
      <p v-if="!lowStock.length" class="muted-copy">Minden termékből van elég raktáron.</p>
      <RouterLink to="/admin/termekek" class="adm-link">Készlet kezelése</RouterLink>
    </section>
  </div>
</template>
