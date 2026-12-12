import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api': {
        target: 'https://localhost:7021',
        changeOrigin: true,
        // Allow the local ASP.NET Core development certificate for this dev-only proxy.
        secure: false,
      },
    },
  },
})
