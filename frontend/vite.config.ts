import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // Forward /api calls to the .NET backend so the browser sees one origin (no CORS needed).
    proxy: {
      '/api': 'http://localhost:5056',
    },
  },
})
