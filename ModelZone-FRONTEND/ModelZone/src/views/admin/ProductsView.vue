<script setup>
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { storeToRefs } from 'pinia'
import { useAdminStore } from '../../stores/admin'
import { PLACEHOLDER_IMAGE, money } from '../../constants'

// A termékek, kategóriák és márkák a backendből jönnek. A kiválasztott képet az
// API feltölti (POST /api/Uploads/product-image), a termék a kép elérési útját menti.
const admin = useAdminStore()
const { products: items, categories, brands } = storeToRefs(admin)
const editingId = ref(null)
const notice = ref('')
const saving = ref(false)
const imageFile = ref(null)
const imagePreview = ref('')
const form = ref(emptyForm())
const totalAvailable = computed(() => items.value.filter(p => p.available).length)
const lowCount = computed(() => items.value.filter(p => p.stock <= 3).length)

onMounted(async () => {
  await admin.load(admin.loadProducts, admin.loadCategories, admin.loadBrands)
  if (!editingId.value) form.value = emptyForm()
})
onBeforeUnmount(() => { if (imagePreview.value.startsWith('blob:')) URL.revokeObjectURL(imagePreview.value) })

function emptyForm() {
  return { id: 0, name: '', categoryId: categories.value[0]?.id || '', brandId: brands.value[0]?.id || '', price: '', oldPrice: '', stock: 10, badge: '', pieces: '', age: '', description: '', imageUrl: '', isAvailable: true }
}
function clearImage() {
  if (imagePreview.value.startsWith('blob:')) URL.revokeObjectURL(imagePreview.value)
  imageFile.value = null
  imagePreview.value = ''
  form.value.imageUrl = ''
  const input = document.getElementById('admin-product-image')
  if (input) input.value = ''
}
function startAdd() {
  editingId.value = null
  form.value = emptyForm()
  clearImage()
  notice.value = ''
}
function startEdit(product) {
  editingId.value = product.id
  form.value = {
    id: product.id, name: product.name, categoryId: product.categoryId, brandId: product.brandId,
    price: product.price, oldPrice: product.oldPrice || '', stock: product.stock, badge: product.badge,
    pieces: product.pieces, age: product.age, description: product.description, imageUrl: product.imageUrl, isAvailable: product.isAvailable,
  }
  imageFile.value = null
  imagePreview.value = product.imageUrl ? product.image : ''
  notice.value = ''
}
function selectImage(event) {
  const file = event.target.files?.[0]
  if (!file) return
  if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
    notice.value = 'Csak JPG, PNG vagy WebP formátumú képet válassz!'
    event.target.value = ''
    return
  }
  if (file.size > 2 * 1024 * 1024) {
    notice.value = 'A kép legfeljebb 2 MB méretű lehet.'
    event.target.value = ''
    return
  }
  imageFile.value = file
  imagePreview.value = URL.createObjectURL(file)
  notice.value = ''
}
async function saveProduct() {
  notice.value = ''
  if (!form.value.name.trim() || !form.value.price || Number(form.value.price) <= 0) {
    notice.value = 'Add meg a termék nevét és egy érvényes árat!'
    return
  }
  if (!form.value.categoryId || !form.value.brandId) {
    notice.value = 'Válassz kategóriát és márkát! Ha még nincs, hozd létre a „Kategóriák és márkák” oldalon.'
    return
  }
  saving.value = true
  const ok = await admin.saveProduct(form.value, imageFile.value)
  saving.value = false
  if (ok) startAdd()
}
function deleteProduct(p) {
  if (confirm(`Biztosan törlöd ezt a terméket: ${p.name}?`)) admin.deleteProduct(p.id)
}
const statusText = p => !p.isAvailable ? 'Kikapcsolva' : p.stock > 0 ? 'Elérhető' : 'Elfogyott'
</script>

<template>
  <section class="adm-products">
    <header class="adm-head"><h1>Termékek és készlet</h1><span class="muted-copy">{{ items.length }} termék · {{ totalAvailable }} elérhető · {{ lowCount }} kevés készletű</span></header>
    <div class="admin-layout">
      <div class="admin-product-list">
        <div class="section-heading"><h2>Termékek kezelése</h2><button class="yellow-button compact-button" @click="startAdd">＋ Új termék</button></div>
        <div v-for="p in items" :key="p.id" class="admin-product-row">
          <img :src="p.image || PLACEHOLDER_IMAGE" :alt="p.name" class="admin-product-image" />
          <div class="admin-product-info"><strong>{{ p.name }}</strong><small>{{ p.categoryLabel }} · {{ p.brandName }} · {{ money(p.price) }} · készlet: <b :class="{ bad: p.stock <= 3 }">{{ p.stock }} db</b></small><span :class="p.available ? 'stock-available' : 'stock-unavailable'">{{ statusText(p) }}</span></div>
          <div class="admin-product-actions"><button @click="admin.toggleProduct(p)">{{ p.isAvailable ? 'Kikapcsolás' : 'Bekapcsolás' }}</button><button @click="startEdit(p)">Szerkesztés</button><button class="danger-action" @click="deleteProduct(p)">Törlés</button></div>
        </div>
        <p v-if="admin.loading && !items.length" class="muted-copy">Termékek betöltése...</p>
        <p v-else-if="!items.length" class="muted-copy">Még nincs termék. Az „Új termék” gombbal hozzáadhatsz egyet.</p>
      </div>
      <form class="admin-form" @submit.prevent="saveProduct">
        <div class="section-heading"><h2>{{ editingId ? 'Termék szerkesztése' : 'Új termék hozzáadása' }}</h2></div>
        <label>Termék neve<input v-model="form.name" required maxlength="150" placeholder="Például LEGO Technic Ferrari" /></label>
        <label>Kategória<select v-model="form.categoryId"><option v-for="c in categories" :key="c.id" :value="c.id">{{ c.name }}</option></select></label>
        <label>Márka<select v-model="form.brandId"><option v-for="b in brands" :key="b.id" :value="b.id">{{ b.name }}</option></select></label>
        <small v-if="!brands.length || !categories.length" class="muted-copy">Előbb hozz létre kategóriát és márkát a „Kategóriák és márkák” oldalon.</small>
        <label>Ár (Ft)<input v-model="form.price" type="number" min="1" required placeholder="59990" /></label>
        <label>Korábbi ár (Ft, akciónál)<input v-model="form.oldPrice" type="number" min="1" placeholder="Nem kötelező" /></label>
        <label>Készlet (db)<input v-model.number="form.stock" type="number" min="0" /></label>
        <label>Jelölés a kártyán<input v-model="form.badge" maxlength="50" placeholder="Például Újdonság" /></label>
        <label>Darabszám / méretarány<input v-model="form.pieces" maxlength="50" placeholder="Például 1 361 db vagy 1:18" /></label>
        <label>Korosztály<input v-model="form.age" maxlength="20" placeholder="Például 18+" /></label>
        <label class="image-upload-label">Termékkép feltöltése
          <input id="admin-product-image" class="image-file-input" type="file" accept="image/jpeg,image/png,image/webp" @change="selectImage" />
          <span class="image-upload-button">＋ Kép kiválasztása a számítógépről</span>
          <small class="muted-copy">JPG, PNG vagy WebP · maximum 2 MB</small>
        </label>
        <div v-if="imagePreview" class="admin-image-preview"><img :src="imagePreview" alt="A kiválasztott termék képének előnézete" /><button type="button" class="secondary-button" @click="clearImage">Kép eltávolítása</button></div>
        <p v-if="editingId && form.imageUrl && !imageFile" class="muted-copy">A jelenlegi kép megmarad, ha nem választasz másikat.</p>
        <label>Leírás<textarea v-model="form.description" rows="4" maxlength="2000" placeholder="A termék rövid leírása..."></textarea></label>
        <label class="availability-check"><input v-model="form.isAvailable" type="checkbox" /> A termék megjelenik a webshopban</label>
        <div class="admin-form-actions"><button class="yellow-button" type="submit" :disabled="saving">{{ saving ? 'Mentés...' : editingId ? 'Módosítás mentése' : 'Termék hozzáadása' }}</button><button v-if="editingId" type="button" class="secondary-button" @click="startAdd">Mégse</button></div>
        <p v-if="notice" class="admin-notice" role="status">{{ notice }}</p>
      </form>
    </div>
  </section>
</template>
