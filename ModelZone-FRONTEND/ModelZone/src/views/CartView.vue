<script setup>
import { onBeforeUnmount, reactive, ref, watch } from 'vue'
import { storeToRefs } from 'pinia'
import { useShopStore } from '../stores/shop'
import { useAuthStore } from '../stores/auth'
import { PAYMENTS, SHIPPINGS, PLACEHOLDER_IMAGE, money } from '../constants'
const emit = defineEmits(['update-quantity'])
const shop = useShopStore()
const auth = useAuthStore()
const { cartRows: rows, cart } = storeToRefs(shop)

const code = ref(''), error = ref(''), placed = ref(null), submitting = ref(false)
const form = reactive({ name: auth.user?.name || '', phone: '', address: '', shipping: SHIPPINGS[0], payment: PAYMENTS[0], note: '' })
watch(() => auth.user?.name, name => { if (name && !form.name) form.name = name })

// Az összegzés: bejelentkezve a backend számolja (kupon, szállítási díj), vendégként becslés.
const sum = ref(shop.estimateQuote())
let timer = null, sequence = 0
async function refreshQuote() {
  const current = ++sequence
  if (!auth.isLoggedIn || !rows.value.length) { sum.value = shop.estimateQuote(); return }
  try {
    const quote = await shop.fetchQuote(code.value.trim())
    if (current === sequence) sum.value = quote
  } catch {
    if (current === sequence) sum.value = shop.estimateQuote()
  }
}
refreshQuote()
watch([() => cart.value.map(item => `${item.id}:${item.quantity}`).join(','), code, () => auth.isLoggedIn], () => {
  clearTimeout(timer)
  timer = setTimeout(refreshQuote, 350)
})
onBeforeUnmount(() => clearTimeout(timer))

function fallback(event) {
  if (!event.target.src.endsWith(PLACEHOLDER_IMAGE)) event.target.src = PLACEHOLDER_IMAGE
}

async function order() {
  error.value = ''
  if (!form.name.trim() || !form.phone.trim() || !form.address.trim()) { error.value = 'Add meg a nevedet, a telefonszámodat és a szállítási címet.'; return }
  const blocked = rows.value.find(row => !row.orderable || row.quantity > row.stock)
  if (blocked) {
    error.value = blocked.orderable
      ? `A(z) ${blocked.name} termékből csak ${blocked.stock} db van raktáron.`
      : `A(z) ${blocked.name} termék jelenleg nem rendelhető, töröld a kosárból.`
    return
  }
  submitting.value = true
  try {
    placed.value = await shop.placeOrder({ ...form, coupon: code.value.trim() })
  } catch (e) {
    error.value = e.message
  } finally {
    submitting.value = false
  }
}
</script>
<template>
  <section class="content-page">
    <p class="eyebrow">A KIVÁLASZTOTT TERMÉKEID</p><h1>Bevásárlókosár</h1>
    <div v-if="placed" class="success-message" role="status">Köszönjük a rendelésed! Azonosító: <b>MZ-{{ placed.id }}</b>. Az állapotát a <RouterLink to="/fiok">Fiókom</RouterLink> oldalon követheted.</div>
    <p v-else-if="!rows.length" class="empty-state">A kosarad jelenleg üres.</p>
    <div v-else class="cart-panel">
      <div v-for="row in rows" :key="row.id" class="cart-row">
        <img :src="row.image || PLACEHOLDER_IMAGE" :alt="row.name" @error="fallback" />
        <div class="cart-product"><strong>{{ row.name }}</strong><span>{{ money(row.price) }}</span><small v-if="!row.orderable" class="form-error">Jelenleg nem rendelhető</small></div>
        <div class="quantity"><button @click="emit('update-quantity', row.id, -1)">−</button><b>{{ row.quantity }}</b><button @click="emit('update-quantity', row.id, 1)">+</button></div>
        <strong>{{ money(row.price * row.quantity) }}</strong>
      </div>
      <div class="cart-total"><span>Részösszeg</span><strong>{{ money(sum.subtotal) }}</strong></div>
      <div v-if="sum.discount" class="cart-total"><span>Kedvezmény ({{ sum.couponCode }})</span><strong>−{{ money(sum.discount) }}</strong></div>
      <div class="cart-total"><span>Szállítás</span><strong>{{ sum.shipping ? money(sum.shipping) : 'Ingyenes' }}</strong></div>
      <div class="cart-total"><span>Fizetendő</span><strong>{{ money(sum.total) }}</strong></div>
      <p v-if="!auth.isLoggedIn" class="empty-state">A rendelés leadásához <RouterLink to="/belepes?redirect=/kosar">jelentkezz be</RouterLink>. A kosarad megmarad.</p>
      <form v-else class="panel-form checkout" @submit.prevent="order">
        <h2>Szállítás és fizetés</h2>
        <label>Név<input v-model="form.name" autocomplete="name" /></label>
        <label>Telefonszám<input v-model="form.phone" autocomplete="tel" /></label>
        <label>Szállítási cím<input v-model="form.address" autocomplete="street-address" /></label>
        <label>Szállítási mód<select v-model="form.shipping"><option v-for="s in SHIPPINGS" :key="s">{{ s }}</option></select></label>
        <label>Fizetési mód<select v-model="form.payment"><option v-for="p in PAYMENTS" :key="p">{{ p }}</option></select></label>
        <label>Kuponkód (nem kötelező)<input v-model="code" /></label>
        <p v-if="sum.couponMessage" class="form-error" role="alert">{{ sum.couponMessage }}</p>
        <label>Megjegyzés a futárnak<input v-model="form.note" /></label>
        <p v-if="error" class="form-error" role="alert">{{ error }}</p>
        <button class="yellow-button" :disabled="submitting">{{ submitting ? 'Rendelés leadása...' : 'Megrendelés leadása' }}</button>
        <small class="muted">Bemutató pénztár: a rendelés az admin felületen jelenik meg, valódi fizetés nem történik.</small>
      </form>
    </div>
  </section>
</template>
