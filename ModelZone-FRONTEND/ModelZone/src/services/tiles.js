// A kategóriacsempék megjelenése: az F1-es kategória a saját F1-jelet kapja,
// minden más kategória (pl. LEGO) a kockajelet.
export function tileOf(category) {
  return String(category.slug || '').startsWith('f1')
    ? { tile: 'f1-tile', symbolClass: 'f1-symbol', symbol: 'F1' }
    : { tile: 'lego-tile', symbolClass: 'tile-symbol', symbol: '▦' }
}
