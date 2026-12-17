<script setup>
import { computed, onMounted, ref } from 'vue'
import { storeToRefs } from 'pinia'
import { useAdminStore } from '../../stores/admin'

// Kategóriák és márkák kezelése: a termékekhez kötelező mindkettő.
const admin = useAdminStore()
const { categories, brands } = storeToRefs(admin)
onMounted(() => admin.load(admin.loadCategories, admin.loadBrands))

const emptyForm = () => ({ id: 0, name: '', description: '', isFeatured: false })
const categoryForm = ref(emptyForm()), brandForm = ref(emptyForm())
// A főoldalon legfeljebb ennyi kategória jelenhet meg (a backend is ezt követeli meg).
const MAX_FEATURED = 2
const featuredCount = computed(() => categories.value.filter(c => c.isFeatured).length)
const error = ref('')

async function saveCategory() {
  error.value = ''
  if (!categoryForm.value.name.trim()) { error.value = 'Add meg a kategória nevét.'; return }
  if (await admin.saveCategory(categoryForm.value)) categoryForm.value = emptyForm()
}
async function saveBrand() {
  error.value = ''
  if (!brandForm.value.name.trim()) { error.value = 'Add meg a márka nevét.'; return }
  if (await admin.saveBrand(brandForm.value)) brandForm.value = emptyForm()
}
function removeCategory(c) { if (confirm(`Biztosan törlöd a(z) ${c.name} kategóriát?`)) admin.deleteCategory(c.id) }
function removeBrand(b) { if (confirm(`Biztosan törlöd a(z) ${b.name} márkát?`)) admin.deleteBrand(b.id) }
</script>
<template>
  <header class="adm-head"><h1>Kategóriák és márkák</h1></header>
  <p v-if="error" class="form-error" role="alert">{{ error }}</p>
  <div class="adm-cols">
    <section class="adm-card">
      <h2>Kategóriák</h2>
      <p class="muted-copy">Főoldalon kiemelve: <b>{{ featuredCount }} / {{ MAX_FEATURED }}</b>. A főoldal „Legnépszerűbb kategóriák” részében legfeljebb {{ MAX_FEATURED }} kategória jelenik meg, azokat itt választod ki.</p>
      <table class="adm-table"><tbody>
        <tr v-for="c in categories" :key="c.id"><td><b>{{ c.name }}</b> <span v-if="c.isFeatured" class="flag teljesitve">Főoldalon</span><small>{{ c.description }}</small></td><td class="end"><button class="secondary-button" @click="admin.toggleCategoryFeatured(c)">{{ c.isFeatured ? 'Levétel a főoldalról' : 'Főoldalra' }}</button> <button class="secondary-button" @click="categoryForm = { id: c.id, name: c.name, description: c.description, isFeatured: c.isFeatured }">Szerkesztés</button> <button class="secondary-button danger-action" @click="removeCategory(c)">Törlés</button></td></tr>
      </tbody></table>
      <p v-if="!categories.length" class="muted-copy">Még nincs kategória.</p>
      <form class="adm-form" @submit.prevent="saveCategory">
        <h3>{{ categoryForm.id ? 'Kategória szerkesztése' : 'Új kategória' }}</h3>
        <label>Név<input v-model="categoryForm.name" maxlength="100" /></label>
        <label>Leírás<input v-model="categoryForm.description" maxlength="1000" /></label>
        <label class="availability-check"><input v-model="categoryForm.isFeatured" type="checkbox" /> Megjelenik a főoldalon (legfeljebb {{ MAX_FEATURED }} kategória)</label>
        <div class="admin-form-actions"><button class="yellow-button">{{ categoryForm.id ? 'Mentés' : 'Létrehozás' }}</button><button v-if="categoryForm.id" type="button" class="secondary-button" @click="categoryForm = emptyForm()">Mégse</button></div>
      </form>
    </section>
    <section class="adm-card">
      <h2>Márkák</h2>
      <table class="adm-table"><tbody>
        <tr v-for="b in brands" :key="b.id"><td><b>{{ b.name }}</b><small>{{ b.description }}</small></td><td class="end"><button class="secondary-button" @click="brandForm = { id: b.id, name: b.name, description: b.description || '' }">Szerkesztés</button> <button class="secondary-button danger-action" @click="removeBrand(b)">Törlés</button></td></tr>
      </tbody></table>
      <p v-if="!brands.length" class="muted-copy">Még nincs márka.</p>
      <form class="adm-form" @submit.prevent="saveBrand">
        <h3>{{ brandForm.id ? 'Márka szerkesztése' : 'Új márka' }}</h3>
        <label>Név<input v-model="brandForm.name" maxlength="100" /></label>
        <label>Leírás<input v-model="brandForm.description" maxlength="1000" /></label>
        <div class="admin-form-actions"><button class="yellow-button">{{ brandForm.id ? 'Mentés' : 'Létrehozás' }}</button><button v-if="brandForm.id" type="button" class="secondary-button" @click="brandForm = emptyForm()">Mégse</button></div>
      </form>
    </section>
  </div>
  <p class="muted-copy">Kategória vagy márka csak akkor törölhető, ha nincs hozzá tartozó termék.</p>
</template>
