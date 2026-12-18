<script setup>
import { computed } from 'vue'
import { storeToRefs } from 'pinia'
import ProductCard from '../components/ProductCard.vue'
import { useShopStore } from '../stores/shop'
import { tileOf } from '../services/tiles'
const props = defineProps(['products', 'favorites'])
defineEmits(['toggle-favorite'])
const { categories, loading } = storeToRefs(useShopStore())
const countIn = category => props.products.filter(p => p.category === category.slug).length
// A "Legnépszerűbb kategóriák" részben legfeljebb 2 kategória látszik: azok, amelyeket az admin kiemelt.
const featuredCategories = computed(() => categories.value.filter(category => category.isFeatured).slice(0, 2))
</script>
<template>
  <div class="home-page">
    <section class="hero">
      <div class="hero-copy">
        <p class="eyebrow">ÉPÍTSD MEG A SAJÁT VILÁGOD</p>
        <h1>MODEL<span>ZONE</span></h1>
        <h2>LEGO készletek és modellek egy helyen.</h2>
        <RouterLink to="/kategoriak" class="yellow-button">Fedezd fel kínálatunkat <b>→</b></RouterLink>
      </div>
      <div class="hero-visual"><div class="hero-glow"></div><div class="hero-car">🏎️</div><div class="hero-blocks">▦ ▦ ▦</div><span class="hero-caption">BUILD YOUR PASSION</span></div>
    </section>

    <section class="section-block">
      <div class="section-heading"><h2>Kiemelt termékek</h2><RouterLink to="/termekek">Összes termék <b>→</b></RouterLink></div>
      <p v-if="loading" class="muted-copy">Termékek betöltése...</p>
      <p v-else-if="!products.length" class="empty-state">Jelenleg nincs megvásárolható termék. Nézz vissza hamarosan!</p>
      <div v-else class="product-grid"><ProductCard v-for="p in products.slice(0, 4)" :key="p.id" :product="p" :favorite="favorites.includes(p.id)" @toggle-favorite="$emit('toggle-favorite', $event)" /></div>
    </section>

    <section v-if="featuredCategories.length" class="section-block categories-section">
      <div class="section-heading"><h2>Legnépszerűbb kategóriák</h2><RouterLink to="/kategoriak">Összes kategória <b>→</b></RouterLink></div>
      <div class="category-grid">
        <RouterLink v-for="c in featuredCategories" :key="c.id" :to="`/kategoriak/${c.slug}`" class="category-tile" :class="tileOf(c).tile"><span :class="tileOf(c).symbolClass">{{ tileOf(c).symbol }}</span><span><small>{{ countIn(c) }} TERMÉK</small><strong>{{ c.name }}</strong></span><b>→</b></RouterLink>
      </div>
    </section>
  </div>
  <div class="deployment-test">
  ModelZone – frissítési teszt sikeres!
</div>
</template>
