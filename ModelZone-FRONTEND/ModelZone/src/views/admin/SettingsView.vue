<script setup>
import { onMounted } from 'vue'
import { storeToRefs } from 'pinia'
import { useAdminStore } from '../../stores/admin'
const admin = useAdminStore()
const { settings } = storeToRefs(admin)
onMounted(() => admin.load(admin.loadSettings))
</script>
<template>
  <header class="adm-head"><h1>Beállítások</h1></header>
  <div class="adm-cols">
    <form class="adm-card adm-form" @submit.prevent="admin.saveSettings()">
      <h2>Webshop adatai</h2>
      <label>Webshop neve<input v-model="settings.shopName" maxlength="100" /></label>
      <label>Kapcsolati e-mail<input v-model="settings.contactEmail" type="email" maxlength="150" /></label>
      <label>Szállítási díj (Ft)<input v-model.number="settings.shippingFee" type="number" min="0" /></label>
      <label>Ingyenes szállítás ettől (Ft)<input v-model.number="settings.freeShippingFrom" type="number" min="0" /></label>
      <button class="yellow-button">Beállítások mentése</button>
      <small class="muted-copy">A mentés után a pénztárban a következő rendelésnél már az új díjak érvényesek.</small>
    </form>
  </div>
</template>
