<script setup>
import { computed } from 'vue'
import { storeToRefs } from 'pinia'
import { useRoute } from 'vue-router'
import ProductCard from '../components/ProductCard.vue'
import { useShopStore } from '../stores/shop'
import { tileOf } from '../services/tiles'
const props = defineProps(['products', 'favorites'])
defineEmits(['toggle-favorite'])
const { categories, loading } = storeToRefs(useShopStore())
const route = useRoute()
const selected = computed(() => String(route.params.category || '').toLowerCase())
const isListing = computed(() => !selected.value)
const current = computed(() => categories.value.find(c => c.slug === selected.value))
const title = computed(() => current.value?.name || 'Kategória')
const items = computed(() => props.products.filter(p => !selected.value || p.category === selected.value))
const countIn = category => props.products.filter(p => p.category === category.slug).length
</script>
<template>
  <section class="content-page category-page">
    <div class="breadcrumb"><RouterLink to="/">Főoldal</RouterLink> / <span v-if="!isListing"> <RouterLink to="/kategoriak">Kategóriák</RouterLink> / {{ title }}</span><span v-else>Kategóriák</span></div>
    <template v-if="isListing">
      <div class="page-title-row"><div><p class="eyebrow">VÁLOGASS KÍNÁLATUNKBÓL</p><h1>Kategóriák</h1><p class="muted-copy">Válaszd ki, melyik termékkategóriát szeretnéd megnézni.</p></div></div>
      <p v-if="loading" class="muted-copy">Kategóriák betöltése...</p>
      <p v-else-if="!categories.length" class="empty-state">Jelenleg nincs elérhető kategória.</p>
      <div v-else class="category-grid category-choice-grid">
        <RouterLink v-for="c in categories" :key="c.id" :to="`/kategoriak/${c.slug}`" class="category-tile category-choice" :class="tileOf(c).tile"><span :class="tileOf(c).symbolClass">{{ tileOf(c).symbol }}</span><span><small>{{ countIn(c) }} TERMÉK</small><strong>{{ c.name }}</strong><small v-if="c.description">{{ c.description }}</small></span><b>Megnézem →</b></RouterLink>
      </div>
    </template>
    <template v-else-if="!loading && !current">
      <div class="empty-state"><h2>Ez a kategória nem található.</h2><RouterLink to="/kategoriak" class="yellow-button">Vissza a kategóriákhoz</RouterLink></div>
    </template>
    <template v-else>
      <div class="category-switcher"><RouterLink to="/kategoriak" class="back-categories">← Összes kategória</RouterLink><div class="category-tabs"><RouterLink v-for="c in categories" :key="c.id" :to="`/kategoriak/${c.slug}`" :class="{ active: selected === c.slug }">{{ c.name }}</RouterLink></div></div>
      <div class="page-title-row"><div><p class="eyebrow">MODELZONE KÍNÁLAT</p><h1>{{ title }}</h1></div><span>{{ items.length }} termék</span></div>
      <p v-if="loading" class="muted-copy">Termékek betöltése...</p>
      <div v-else-if="items.length" class="product-grid"><ProductCard v-for="p in items" :key="p.id" :product="p" :favorite="favorites.includes(p.id)" @toggle-favorite="$emit('toggle-favorite', $event)" /></div>
      <div v-else class="empty-state"><h2>Jelenleg nincs termék ebben a kategóriában.</h2><RouterLink to="/kategoriak" class="yellow-button">Vissza a kategóriákhoz</RouterLink></div>
    </template>
  </section>
</template>
