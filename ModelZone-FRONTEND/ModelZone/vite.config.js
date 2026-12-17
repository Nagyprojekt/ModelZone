
import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import { fileURLToPath } from 'node:url'

const backendWwwroot = fileURLToPath(
  new URL(
    '../../MODELZONE-BACKEND/MODELZONE/MODELZONE/wwwroot',
    import.meta.url
  )
)

export default defineConfig({
  plugins: [vue()],

  build: {
    outDir: backendWwwroot,
    emptyOutDir: true
  }
})
