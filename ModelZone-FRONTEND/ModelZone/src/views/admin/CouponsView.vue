<script setup>
import { onMounted, ref } from 'vue'
import { storeToRefs } from 'pinia'
import { useAdminStore } from '../../stores/admin'
const admin = useAdminStore()
const { coupons } = storeToRefs(admin)
onMounted(() => admin.load(admin.loadCoupons))
const form = ref({ code: '', type: 'percent', value: '' }), error = ref('')
async function add() {
  const code = form.value.code.trim().toUpperCase(), value = Number(form.value.value)
  if (!code || !(value > 0) || (form.value.type === 'percent' && value > 100)) { error.value = 'Adj meg kuponkódot és érvényes értéket (százaléknál legfeljebb 100).'; return }
  error.value = ''
  if (await admin.addCoupon(code, form.value.type, value)) form.value = { code: '', type: 'percent', value: '' }
}
function remove(c) { if (confirm(`Biztosan törlöd a(z) ${c.code} kupont?`)) admin.deleteCoupon(c.id) }
</script>
<template>
  <header class="adm-head"><h1>Kuponok</h1></header>
  <div class="adm-cols wide-first">
    <section class="adm-card flush"><table class="adm-table">
      <thead><tr><th>Kód</th><th>Kedvezmény</th><th>Felhasználva</th><th>Aktív</th><th></th></tr></thead>
      <tbody><tr v-for="c in coupons" :key="c.id"><td><b>{{ c.code }}</b></td><td>{{ c.type === 'percent' ? c.value + '%' : c.value.toLocaleString('hu-HU') + ' Ft' }}</td><td>{{ c.used }}×</td>
        <td><input :checked="c.active" type="checkbox" :aria-label="`${c.code} aktív`" @change="admin.toggleCoupon(c)" /></td><td class="end"><button class="secondary-button danger-action" @click="remove(c)">Törlés</button></td></tr></tbody>
      <caption v-if="!coupons.length" class="adm-empty">Még nincs kupon. Az űrlappal hozhatsz létre egyet.</caption>
    </table></section>
    <form class="adm-card adm-form" @submit.prevent="add">
      <h2>Új kupon</h2>
      <label>Kuponkód<input v-model="form.code" placeholder="TAVASZ15" maxlength="50" /></label>
      <label>Típus<select v-model="form.type"><option value="percent">Százalékos (%)</option><option value="fixed">Fix összeg (Ft)</option></select></label>
      <label>Érték<input v-model="form.value" type="number" min="1" /></label>
      <p v-if="error" class="form-error" role="alert">{{ error }}</p>
      <button class="yellow-button">Kupon létrehozása</button>
    </form>
  </div>
</template>
