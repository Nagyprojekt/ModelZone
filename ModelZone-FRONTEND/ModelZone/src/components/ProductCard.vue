<script setup>
import { money, PLACEHOLDER_IMAGE } from '../constants'
defineProps({ product: { type: Object, required: true }, favorite: Boolean })
defineEmits(['toggle-favorite'])
// Ha a kép nem tölthető be (pl. törölt fájl), a helyettesítő kép jelenik meg.
function fallback(event) {
  if (!event.target.src.endsWith(PLACEHOLDER_IMAGE)) event.target.src = PLACEHOLDER_IMAGE
}
</script>
<template>
  <article class="product-card">
    <button class="favorite-toggle" :class="{ active: favorite }" @click="$emit('toggle-favorite', product.id)" :aria-label="favorite ? 'Eltávolítás a kedvencekből' : 'Hozzáadás a kedvencekhez'">♥</button>
    <RouterLink :to="`/termek/${product.id}`" class="product-image"><img :src="product.image" :alt="product.name" @error="fallback" /><span v-if="product.badge" class="product-badge">{{ product.badge }}</span></RouterLink>
    <div class="product-info"><small>{{ product.categoryLabel }}</small><RouterLink :to="`/termek/${product.id}`" class="product-name">{{ product.name }}</RouterLink><strong>{{ money(product.price) }} <s v-if="product.oldPrice" class="old-price">{{ money(product.oldPrice) }}</s></strong></div>
  </article>
</template>
