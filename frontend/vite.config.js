import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Where /api goes. Default: the local API.
// API_TARGET=https://tripplanner.tail3e2db2.ts.net npm run dev
const apiTarget = process.env.API_TARGET ?? 'http://localhost:8080'

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api': {
        target: apiTarget,
        changeOrigin: true,   // sends Host: tripplanner.tail3e2db2.ts.net, which Tailscale needs to route it
      },
    },
  },
  envDir: '../',
})

