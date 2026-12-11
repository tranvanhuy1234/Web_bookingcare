import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
export default defineConfig({
  plugins: [react()],
  server: { port: 5173, strictPort: true, proxy: { '/hubs': { target: 'http://localhost:5000', changeOrigin: true, ws: true }, '/api': { target: 'http://localhost:5000', changeOrigin: true }, '/uploads/avatars': { target: 'http://localhost:5000', changeOrigin: true }, '/uploads/specialties': { target: 'http://localhost:5000', changeOrigin: true } } },
  test: { environment: 'jsdom', setupFiles: ['./src/test/setup.js'], include: ['src/**/*.test.{js,jsx}'], restoreMocks: true },
})
