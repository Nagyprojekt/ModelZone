<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../../stores/auth'
const auth = useAuthStore()
const router = useRouter(), email = ref(''), password = ref(''), error = ref('')
async function login() {
  error.value = ''
  if (!email.value.trim() || !password.value) { error.value = 'Add meg az e-mail-címet és a jelszót.'; return }
  try {
    await auth.login(email.value, password.value)
    if (!auth.isAdmin) {
      auth.logout()
      error.value = 'Ehhez a fiókhoz nincs admin jogosultság.'
      return
    }
    router.push('/admin')
  } catch (e) {
    error.value = e.message
  }
}
</script>
<template>
  <section class="adm-login">
    <form class="adm-login-card" @submit.prevent="login">
      <h1>Admin belépés</h1>
      <label>E-mail-cím<input v-model="email" type="email" autocomplete="username" autofocus /></label>
      <label>Jelszó<input v-model="password" type="password" autocomplete="current-password" /></label>
      <p v-if="error" class="form-error" role="alert">{{ error }}</p>
      <button class="yellow-button full-width" :disabled="auth.busy">{{ auth.busy ? 'Egy pillanat...' : 'Belépés' }}</button>
      <small class="muted-copy">Az admin fiók a backend indításakor jön létre (user-secrets: AdminAccount).</small>
    </form>
  </section>
</template>
