import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  server: {
    // Frontend code calls relative /api URLs; in dev Vite forwards them to the
    // API process, so the dev loop never deals with CORS. (The API still ships
    // a CORS policy for setups that bypass the proxy.)
    proxy: {
      '/api': 'http://localhost:5050',
      '/health': 'http://localhost:5050',
    },
  },
  test: {
    environment: 'jsdom',
    setupFiles: './src/test/setup.ts',
  },
});
