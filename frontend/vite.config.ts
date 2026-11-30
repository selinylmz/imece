import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Geliştirmede iki backend'e proxy: .NET API (5080) ve Java sözleşme servisi (8081).
// Üretimde aynı yönlendirmeyi nginx yapar (bkz. nginx.conf).
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api/contracts': { target: 'http://localhost:8081', changeOrigin: true },
      '/api': { target: 'http://localhost:5080', changeOrigin: true },
    },
  },
});
