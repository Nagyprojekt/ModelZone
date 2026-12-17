import { ref } from 'vue'
import { defineStore } from 'pinia'

// Rövid, eltűnő üzenetek (siker / hiba) az egész alkalmazásban.
export const useUiStore = defineStore('ui', () => {
  const notice = ref(null)
  let timer = null

  function notify(text, type = 'info') {
    notice.value = { text, type }
    clearTimeout(timer)
    timer = setTimeout(() => { notice.value = null }, type === 'error' ? 6000 : 3500)
  }
  function clear() { notice.value = null }

  return { notice, notify, clear }
})
