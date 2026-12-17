<script setup>
import { ref, watch } from 'vue'
import api from '../services/api'
import { mapOrder } from '../services/mappers'
import { useAuthStore } from '../stores/auth'
import { STATUSES, money } from '../constants'
const auth = useAuthStore()
const props = defineProps(['user'])

const newEmail = ref(props.user?.email || ''), emailPassword = ref('')
const currentPassword = ref(''), newPassword = ref('')
const emailMessage = ref(''), emailError = ref(''), passwordMessage = ref(''), passwordError = ref('')
const orders = ref([]), ordersLoading = ref(false), ordersError = ref('')

async function loadOrders() {
  if (!props.user) { orders.value = []; return }
  ordersLoading.value = true
  ordersError.value = ''
  try {
    const { data } = await api.get('/Orders/my-orders')
    orders.value = data.map(mapOrder)
  } catch (error) {
    ordersError.value = error.message
  } finally {
    ordersLoading.value = false
  }
}
watch(() => props.user?.id, () => { newEmail.value = props.user?.email || ''; loadOrders() }, { immediate: true })

async function saveEmail() {
  emailMessage.value = emailError.value = ''
  if (!newEmail.value.includes('@')) { emailError.value = 'Adj meg egy érvényes e-mail-címet.'; return }
  if (!emailPassword.value) { emailError.value = 'A módosításhoz add meg a jelenlegi jelszavad.'; return }
  try {
    await auth.changeEmail(newEmail.value, emailPassword.value)
    emailPassword.value = ''
    emailMessage.value = 'Az e-mail-cím módosítva. Mostantól ezzel tudsz belépni.'
  } catch (error) { emailError.value = error.message }
}

async function savePassword() {
  passwordMessage.value = passwordError.value = ''
  if (!currentPassword.value) { passwordError.value = 'Add meg a jelenlegi jelszavad.'; return }
  if (newPassword.value.length < 6) { passwordError.value = 'Az új jelszó legalább 6 karakter legyen.'; return }
  try {
    await auth.changePassword(currentPassword.value, newPassword.value)
    currentPassword.value = newPassword.value = ''
    passwordMessage.value = 'A jelszó módosítva.'
  } catch (error) { passwordError.value = error.message }
}
</script>
<template>
  <section class="content-page account-page">
    <p class="eyebrow">SZEMÉLYES ADATOK</p><h1>Fiókom</h1>
    <p v-if="!user" class="empty-state">A fiók megtekintéséhez először jelentkezz be. <RouterLink to="/belepes">Bejelentkezés</RouterLink></p>
    <template v-else>
      <div class="account-grid">
        <form class="panel-form" @submit.prevent="saveEmail">
          <h2>E-mail-cím módosítása</h2>
          <label>Új e-mail-cím<input v-model="newEmail" type="email" autocomplete="email" /></label>
          <label>Jelenlegi jelszó<input v-model="emailPassword" type="password" autocomplete="current-password" /></label>
          <p v-if="emailError" class="form-error" role="alert">{{ emailError }}</p>
          <p v-if="emailMessage" class="success-message">{{ emailMessage }}</p>
          <button class="yellow-button">Mentés</button>
        </form>
        <form class="panel-form" @submit.prevent="savePassword">
          <h2>Jelszó módosítása</h2>
          <label>Jelenlegi jelszó<input v-model="currentPassword" type="password" autocomplete="current-password" /></label>
          <label>Új jelszó<input v-model="newPassword" type="password" autocomplete="new-password" placeholder="Új jelszó" /></label>
          <p v-if="passwordError" class="form-error" role="alert">{{ passwordError }}</p>
          <p v-if="passwordMessage" class="success-message">{{ passwordMessage }}</p>
          <button class="yellow-button">Jelszó módosítása</button>
        </form>
      </div>
      <div class="orders-panel">
        <h2>Korábbi rendelések</h2>
        <p v-if="ordersLoading" class="muted">Rendelések betöltése...</p>
        <p v-else-if="ordersError" class="form-error">{{ ordersError }}</p>
        <p v-else-if="!orders.length" class="muted">Még nem adtál le rendelést.</p>
        <div v-for="order in orders" :key="order.id" class="order-row">
          <strong>{{ order.code }}</strong>
          <span>{{ new Date(order.date).toLocaleDateString('hu-HU') }} · {{ STATUSES[order.status] || order.status }}<br /><small>{{ order.items.map(i => `${i.name} × ${i.quantity}`).join(', ') }}</small></span>
          <b>{{ money(order.total) }}</b>
        </div>
      </div>
    </template>
  </section>
</template>
