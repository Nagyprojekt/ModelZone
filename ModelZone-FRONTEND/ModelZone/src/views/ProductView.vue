<script setup>
import { computed } from 'vue'
import { storeToRefs } from 'pinia'
import { useRoute } from 'vue-router'
import { useShopStore } from '../stores/shop'
import { money, PLACEHOLDER_IMAGE } from '../constants'
const props = defineProps(['products', 'favorites'])
const emit = defineEmits(['toggle-favorite', 'add-to-cart'])
const { loading } = storeToRefs(useShopStore())
const route = useRoute()
const product = computed(() => props.products.find(p => String(p.id) === String(route.params.id)))
const favorite = computed(() => product.value && props.favorites.includes(product.value.id))
function fallback(event) {
  if (!event.target.src.endsWith(PLACEHOLDER_IMAGE)) event.target.src = PLACEHOLDER_IMAGE
}
</script>
<template>
  <section v-if="product" class="content-page product-detail">
    <div class="breadcrumb"><RouterLink to="/">Főoldal</RouterLink> / {{ product.name }}</div>
    <div class="detail-layout">
      <div class="detail-image"><img :src="product.image" :alt="product.name" @error="fallback" /></div>
      <div class="detail-copy">
        <p class="eyebrow">{{ product.categoryLabel }}</p>
        <h1>{{ product.name }}</h1>
        <div class="detail-price">{{ money(product.price) }} <s v-if="product.oldPrice" class="old-price">{{ money(product.oldPrice) }}</s></div>
        <p class="detail-description">{{ product.description }}</p>
        <div class="spec-list">
          <div><span>Kategória</span><strong>{{ product.categoryLabel }}</strong></div>
          <div v-if="product.brandName"><span>Márka</span><strong>{{ product.brandName }}</strong></div>
          <div v-if="product.age"><span>Életkor</span><strong>{{ product.age }}</strong></div>
          <div v-if="product.pieces"><span>Darabszám / méretarány</span><strong>{{ product.pieces }}</strong></div>
        </div>
        <div class="detail-buttons">
          <button class="yellow-button" @click="emit('add-to-cart', product.id)">Kosárba teszem</button>
          <button class="outline-button" :class="{ selected: favorite }" @click="emit('toggle-favorite', product.id)">♥ {{ favorite ? 'Kedvenc' : 'Kedvencekhez' }}</button>
        </div>
        <p class="stock-note">● Raktáron: {{ product.stock }} db</p>
      </div>
    </div>
  </section>
  <section v-else-if="loading" class="content-page"><p class="muted-copy">Termék betöltése...</p></section>
  <section v-else class="content-page"><h1>A termék nem található.</h1><RouterLink to="/">Vissza a főoldalra</RouterLink></section>
</template>
