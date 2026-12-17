<script setup>
import { ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
const auth = useAuthStore()
const route = useRoute(), router = useRouter()
const mode = ref(route.query.auth === 'register' ? 'register' : 'login')
const name = ref(''), email = ref(''), password = ref(''), error = ref('')
watch(() => route.query.auth, value => mode.value = value === 'register' ? 'register' : 'login')

// Belépés után ide megyünk (pl. a kosárból érkezőt vissza a kosárhoz). Csak saját oldal lehet.
function target() {
  const redirect = route.query.redirect
  return typeof redirect === 'string' && redirect.startsWith('/') && !redirect.startsWith('//') ? redirect : '/fiok'
}

async function submit() {
  error.value = ''
  if (!email.value.trim() || !password.value.trim() || (mode.value === 'register' && !name.value.trim())) { error.value = 'Kérjük, tölts ki minden kötelező mezőt.'; return }
  try {
    if (mode.value === 'register') await auth.register(name.value, email.value, password.value)
    else await auth.login(email.value, password.value)
    password.value = ''
    router.push(target())
  } catch (e) {
    error.value = e.message
  }
}
</script>
<template>
  <section class="auth-page">
    <div class="auth-card">
      <p class="eyebrow">ÜDVÖZLÜNK A MODELZONE-ON</p>
      <h1>{{ mode === 'register' ? 'Fiók létrehozása' : 'Bejelentkezés' }}</h1>
      <div class="auth-tabs">
        <button type="button" :class="{ active: mode === 'login' }" @click="mode = 'login'; router.replace('/belepes')">Bejelentkezés</button>
        <button type="button" :class="{ active: mode === 'register' }" @click="mode = 'register'; router.replace('/belepes?auth=register')">Regisztráció</button>
      </div>
      <form @submit.prevent="submit">
        <label v-if="mode === 'register'">Teljes név<input v-model="name" autocomplete="name" placeholder="Teljes neved" /></label>
        <label>E-mail-cím<input v-model="email" type="email" autocomplete="email" placeholder="pelda@email.com" /></label>
        <label>Jelszó<input v-model="password" type="password" :autocomplete="mode === 'register' ? 'new-password' : 'current-password'" placeholder="Jelszó" /></label>
        <small v-if="mode === 'register'" class="demo-note">A jelszó legalább 6 karakter legyen, tartalmazzon kis- és nagybetűt, számot és speciális karaktert (pl. !).</small>
        <p v-if="error" class="form-error" role="alert">{{ error }}</p>
        <button class="yellow-button full-width" :disabled="auth.busy">{{ auth.busy ? 'Egy pillanat...' : (mode === 'register' ? 'Regisztráció' : 'Bejelentkezés') }}</button>
      </form>
    </div>
  </section>
</template>
