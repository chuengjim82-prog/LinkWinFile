import path from 'node:path'
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      '@': path.resolve(import.meta.dirname, 'src')
    }
  },
  server: {
    host: '127.0.0.1',
    port: 6681,
    strictPort: true,
    proxy: {
      '/api': {
        target: 'http://localhost:6604',
        changeOrigin: true
      }
    }
  }
})
