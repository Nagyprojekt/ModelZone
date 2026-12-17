import { createRouter, createWebHistory } from 'vue-router'
import HomeView from '../views/HomeView.vue'
import CategoryView from '../views/CategoryView.vue'
import AllProductsView from '../views/AllProductsView.vue'
import ProductView from '../views/ProductView.vue'
import FavoritesView from '../views/FavoritesView.vue'
import AccountView from '../views/AccountView.vue'
import AuthView from '../views/AuthView.vue'
import CartView from '../views/CartView.vue'
import AdminLayout from '../layouts/AdminLayout.vue'
import AdminLogin from '../views/admin/AdminLogin.vue'
import DashboardView from '../views/admin/DashboardView.vue'
import OrdersView from '../views/admin/OrdersView.vue'
import ProductsView from '../views/admin/ProductsView.vue'
import CatalogView from '../views/admin/CatalogView.vue'
import UsersView from '../views/admin/UsersView.vue'
import CouponsView from '../views/admin/CouponsView.vue'
import SettingsView from '../views/admin/SettingsView.vue'
import { useAuthStore } from '../stores/auth'

const router = createRouter({
  history: createWebHistory(),
  scrollBehavior: () => ({ top: 0 }),
  routes: [
    { path: '/', component: HomeView },
    { path: '/kategoriak', component: CategoryView },
    { path: '/kategoriak/:category', component: CategoryView },
    { path: '/termekek', component: AllProductsView },
    { path: '/termek/:id', component: ProductView },
    { path: '/kedvencek', component: FavoritesView },
    { path: '/fiok', component: AccountView },
    { path: '/belepes', component: AuthView },
    { path: '/kosar', component: CartView },
    { path: '/admin/belepes', component: AdminLogin },
    { path: '/admin', component: AdminLayout, children: [
      { path: '', component: DashboardView },
      { path: 'rendelesek', component: OrdersView },
      { path: 'termekek', component: ProductsView },
      { path: 'kategoriak', component: CatalogView },
      { path: 'felhasznalok', component: UsersView },
      { path: 'kuponok', component: CouponsView },
      { path: 'beallitasok', component: SettingsView },
    ] },
  ],
})

// Az admin oldalak csak Admin szerepkörű, bejelentkezett felhasználónak érhetők el.
// (A valódi védelmet a backend adja: minden admin végpont [Authorize(Roles = "Admin")].)
router.beforeEach(to => {
  if (!to.path.startsWith('/admin') || to.path === '/admin/belepes') return true
  const auth = useAuthStore()
  return auth.isLoggedIn && auth.isAdmin ? true : '/admin/belepes'
})

export default router
