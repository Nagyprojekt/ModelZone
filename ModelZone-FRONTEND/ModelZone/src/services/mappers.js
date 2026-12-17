import { assetUrl } from './api'
import { PLACEHOLDER_IMAGE } from '../constants'

// "F1 modellek" -> "f1-modellek": a kategóriaoldal webcíméhez.
export function slugify(text) {
  return String(text || '')
    .normalize('NFD').replace(/[\u0300-\u036f]/g, '')
    .toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '')
}

export function mapCategory(dto) {
  return { id: dto.id, name: dto.name, description: dto.description || '', slug: slugify(dto.name), isFeatured: Boolean(dto.isFeatured) }
}

// Backend ProductDto -> a frontend által használt termékobjektum
export function mapProduct(dto) {
  const stock = Number(dto.stock ?? 0)
  const isAvailable = dto.isAvailable !== false
  return {
    id: dto.id,
    name: dto.name,
    description: dto.description || '',
    price: Number(dto.price),
    oldPrice: dto.oldPrice != null ? Number(dto.oldPrice) : null,
    stock,
    isAvailable,
    // Csak az elérhető, raktáron lévő termék rendelhető.
    available: isAvailable && stock > 0,
    badge: dto.badge || '',
    pieces: dto.pieces || '',
    age: dto.age || '',
    imageUrl: dto.imageUrl || '',
    image: assetUrl(dto.imageUrl) || PLACEHOLDER_IMAGE,
    categoryId: dto.categoryId,
    categoryLabel: dto.categoryName || '',
    category: slugify(dto.categoryName),
    brandId: dto.brandId,
    brandName: dto.brandName || '',
  }
}

// Frontend termék -> backend ProductDto (módosításhoz, pl. elérhetőség átkapcsolásához)
export function toProductBody(p) {
  return {
    id: p.id || 0,
    name: String(p.name || '').trim(),
    description: String(p.description || '').trim(),
    price: Number(p.price),
    oldPrice: p.oldPrice ? Number(p.oldPrice) : null,
    stock: Math.max(0, Number(p.stock) || 0),
    imageUrl: p.imageUrl || '',
    badge: String(p.badge || '').trim(),
    pieces: String(p.pieces || '').trim(),
    age: String(p.age || '').trim(),
    isAvailable: p.isAvailable !== false,
    categoryId: Number(p.categoryId),
    brandId: Number(p.brandId),
  }
}

// Backend OrderDto -> a nézetekben használt rendelés
export function mapOrder(dto) {
  return {
    id: dto.id,
    code: `MZ-${dto.id}`,
    date: dto.orderDate,
    userId: dto.userId,
    userEmail: dto.userEmail || '',
    customer: { name: dto.customerName || '', phone: dto.phone || '', address: dto.shippingAddress || '' },
    items: (dto.items || []).map(i => ({ id: i.id, productId: i.productId, name: i.productName, price: Number(i.price), quantity: i.quantity })),
    shipping: dto.shippingMethod || '',
    shippingFee: Number(dto.shippingFee || 0),
    payment: dto.paymentMethod || '',
    coupon: dto.couponCode || '',
    discount: Number(dto.discountAmount || 0),
    total: Number(dto.totalPrice || 0),
    status: dto.status,
    note: dto.note || '',
  }
}

export function mapUser(dto) {
  return {
    id: dto.id,
    name: dto.name,
    email: dto.email,
    createdAt: dto.createdAt || null,
    status: dto.isBanned ? 'tiltott' : 'aktiv',
    isAdmin: Boolean(dto.isAdmin),
    count: dto.orderCount || 0,
    spent: Number(dto.totalSpent || 0),
  }
}

export function mapCoupon(dto) {
  return { id: dto.id, code: dto.code, type: dto.type, value: Number(dto.value), active: dto.isActive, used: dto.usedCount || 0 }
}
