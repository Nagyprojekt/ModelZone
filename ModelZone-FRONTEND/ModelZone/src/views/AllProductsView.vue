<script setup>
import { storeToRefs } from 'pinia'
import ProductCard from '../components/ProductCard.vue'
import { useShopStore } from '../stores/shop'
defineProps(['products', 'favorites'])
defineEmits(['toggle-favorite'])
const { loading } = storeToRefs(useShopStore())
</script>
<template>
  <section class="content-page category-page">
    <div class="breadcrumb"><RouterLink to="/">Főoldal</RouterLink> / Összes termék</div>
    <div class="page-title-row"><div><p class="eyebrow">MODELZONE KÍNÁLAT</p><h1>Összes termék</h1></div><span>{{ products.length }} termék</span></div>
    <RouterLink to="/kategoriak" class="back-categories">Böngészés kategóriák szerint →</RouterLink>
    <p v-if="loading" class="muted-copy">Termékek betöltése...</p>
    <div v-else-if="products.length" class="product-grid"><ProductCard v-for="p in products" :key="p.id" :product="p" :favorite="favorites.includes(p.id)" @toggle-favorite="$emit('toggle-favorite', $event)" /></div>
    <div v-else class="empty-state"><h2>Jelenleg nincs megvásárolható termék.</h2><RouterLink to="/" class="yellow-button">Vissza a főoldalra</RouterLink></div>
  </section>
</template>
