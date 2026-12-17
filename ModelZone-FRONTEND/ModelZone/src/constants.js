// A rendelés állapotai: a kulcsok a backend értékei, a feliratok magyarul.
export const STATUSES = {
  Pending: 'Új',
  Processing: 'Feldolgozás alatt',
  Shipped: 'Szállítás alatt',
  Delivered: 'Teljesítve',
  Cancelled: 'Lemondva',
}

// A meglévő admin.css ezeket a (magyar) osztályneveket használja a státuszszínekhez.
const STATUS_CLASS = { Pending: 'uj', Processing: 'feldolgozas', Shipped: 'szallitas', Delivered: 'teljesitve', Cancelled: 'lemondva' }
export const statusClass = status => STATUS_CLASS[status] || ''

// Ezeket az értékeket a backend is ellenőrzi (OrderService), ezért pontosan egyezniük kell.
export const PAYMENTS = ['Bankkártya', 'Utánvét', 'Átutalás']
export const SHIPPINGS = ['Házhozszállítás', 'Csomagpont']

export const PLACEHOLDER_IMAGE = '/images/termek-placeholder.svg'

export const money = n => Number(n || 0).toLocaleString('hu-HU') + ' Ft'
