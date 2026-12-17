<script setup>
import { computed } from 'vue'
import ProductCard from '../components/ProductCard.vue'
const props = defineProps(['products', 'favorites'])
defineEmits(['toggle-favorite'])
const items = computed(() => props.products.filter(p => props.favorites.includes(p.id)))
</script>
<template><section class="content-page"><p class="eyebrow">ELMENTETT TERMÉKEID</p><h1>Kedvencek <span class="yellow-text">♥</span></h1><p v-if="!items.length" class="empty-state">Még nem mentettél el terméket a kedvenceid közé.</p><div v-else class="product-grid"><ProductCard v-for="p in items" :key="p.id" :product="p" favorite @toggle-favorite="$emit('toggle-favorite', $event)" /></div></section></template>
