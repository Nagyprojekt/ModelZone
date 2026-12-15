<script setup>
import { computed, onMounted, ref } from 'vue'
import { storeToRefs } from 'pinia'
import { useAdminStore } from '../../stores/admin'
import { money } from '../../constants'
const admin = useAdminStore()
const { users, loading } = storeToRefs(admin)
onMounted(() => admin.load(admin.loadUsers))
const search = ref('')
const rows = computed(() => users.value
  .filter(u => `${u.name} ${u.email}`.toLowerCase().includes(search.value.toLowerCase()))
  .sort((a, b) => (b.createdAt || '').localeCompare(a.createdAt || '') || b.id - a.id))
const date = value => value ? new Date(value).toLocaleDateString('hu-HU') : '—'
function remove(u) { if (confirm(`Biztosan törlöd ${u.name} fiókját? A korábbi rendelései megmaradnak.`)) admin.deleteUser(u.id) }
</script>
<template>
  <header class="adm-head"><h1>Felhasználók <small>{{ users.length }} regisztrált</small></h1><input v-model="search" class="adm-search" placeholder="Keresés név vagy e-mail alapján" aria-label="Felhasználók keresése" /></header>
  <div class="adm-card flush"><div class="adm-scroll"><table class="adm-table">
    <thead><tr><th>Név</th><th>E-mail</th><th>Regisztrált</th><th>Rendelések</th><th>Költés</th><th>Állapot</th><th></th></tr></thead>
    <tbody><tr v-for="u in rows" :key="u.id">
      <td><b>{{ u.name }}</b><small v-if="u.isAdmin">Admin</small></td><td>{{ u.email }}</td><td>{{ date(u.createdAt) }}</td><td>{{ u.count }}</td><td>{{ money(u.spent) }}</td>
      <td><span class="flag" :class="u.status === 'aktiv' ? 'teljesitve' : 'lemondva'">{{ u.status === 'aktiv' ? 'Aktív' : 'Tiltott' }}</span></td>
      <td class="end"><template v-if="!u.isAdmin"><button class="secondary-button" @click="admin.setUserBanned(u.id, u.status === 'aktiv')">{{ u.status === 'aktiv' ? 'Tiltás' : 'Engedélyezés' }}</button> <button class="secondary-button danger-action" @click="remove(u)">Törlés</button></template></td>
    </tr></tbody>
  </table></div>
  <p v-if="loading && !users.length" class="adm-empty">Felhasználók betöltése...</p>
  <p v-else-if="!rows.length" class="adm-empty">Még nincs regisztrált felhasználó, vagy nincs találat.</p></div>
</template>
