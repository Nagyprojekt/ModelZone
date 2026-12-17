<script setup>
import { computed, onMounted, ref } from 'vue'
import { storeToRefs } from 'pinia'
import { useAdminStore } from '../../stores/admin'
import { STATUSES, statusClass, money } from '../../constants'
const admin = useAdminStore()
const { orders, loading } = storeToRefs(admin)
onMounted(() => admin.load(admin.loadOrders))
const filter = ref('mind'), search = ref(''), openId = ref(null)
const rows = computed(() => [...orders.value]
  .filter(o => (filter.value === 'mind' || o.status === filter.value) && `${o.code} ${o.customer.name} ${o.userEmail}`.toLowerCase().includes(search.value.toLowerCase()))
  .sort((a, b) => b.date.localeCompare(a.date)))
const count = key => key === 'mind' ? orders.value.length : orders.value.filter(o => o.status === key).length
// Csak lemondott vagy teljesített rendelés törölhető (a backend is ezt követeli meg).
const deletable = o => o.status === 'Cancelled' || o.status === 'Delivered'
function remove(o) { if (confirm(`Biztosan törlöd a(z) ${o.code} rendelést?`)) admin.deleteOrder(o.id) }
async function changeStatus(o, event) {
  const ok = await admin.setOrderStatus(o.id, event.target.value)
  if (!ok) event.target.value = o.status // sikertelen módosításnál visszaáll a régi érték
}
</script>
<template>
  <header class="adm-head"><h1>Rendelések</h1><input v-model="search" class="adm-search" placeholder="Keresés azonosító, név vagy e-mail alapján" aria-label="Rendelések keresése" /></header>
  <div class="adm-tabs"><button v-for="(label, key) in { mind: 'Mind', ...STATUSES }" :key="key" :class="{ on: filter === key }" @click="filter = key">{{ label }} <b>{{ count(key) }}</b></button></div>
  <div class="adm-card flush"><div class="adm-scroll"><table class="adm-table">
    <thead><tr><th>Azonosító</th><th>Dátum</th><th>Vevő</th><th>Fizetés</th><th>Összeg</th><th>Állapot</th><th></th></tr></thead>
    <tbody>
      <template v-for="o in rows" :key="o.id">
        <tr class="clickable" @click="openId = openId === o.id ? null : o.id">
          <td><b>{{ o.code }}</b></td><td>{{ new Date(o.date).toLocaleDateString('hu-HU') }}</td><td>{{ o.customer.name }}<small>{{ o.userEmail }}</small></td><td>{{ o.payment }}</td><td>{{ money(o.total) }}</td>
          <td @click.stop><select :value="o.status" class="adm-select" :class="statusClass(o.status)" :aria-label="`${o.code} állapota`" @change="changeStatus(o, $event)"><option v-for="(label, key) in STATUSES" :key="key" :value="key">{{ label }}</option></select></td>
          <td class="end"><i class="bi" :class="openId === o.id ? 'bi-chevron-up' : 'bi-chevron-down'" aria-hidden="true"></i></td>
        </tr>
        <tr v-if="openId === o.id" class="detail"><td colspan="7"><div class="adm-detail">
          <div><h3>Tételek</h3><p v-for="i in o.items" :key="i.id">{{ i.quantity }} × {{ i.name }} <b>{{ money(i.price * i.quantity) }}</b></p>
            <p class="muted-copy">Szállítás ({{ o.shipping }}): {{ o.shippingFee ? money(o.shippingFee) : 'ingyenes' }}<span v-if="o.discount"> · kedvezmény ({{ o.coupon }}): −{{ money(o.discount) }}</span></p></div>
          <div><h3>Szállítási adatok</h3><p>{{ o.customer.name }}<br />{{ o.customer.address }}<br />{{ o.customer.phone }}</p><p v-if="o.note" class="muted-copy">Megjegyzés: {{ o.note }}</p></div>
          <button v-if="deletable(o)" class="secondary-button danger-action" @click="remove(o)">Rendelés törlése</button>
          <p v-else class="muted-copy">Törléshez előbb mondd le vagy teljesítsd a rendelést.</p>
        </div></td></tr>
      </template>
    </tbody>
  </table></div>
  <p v-if="loading && !orders.length" class="adm-empty">Rendelések betöltése...</p>
  <p v-else-if="!rows.length" class="adm-empty">Nincs a szűrőnek megfelelő rendelés.</p></div>
</template>
