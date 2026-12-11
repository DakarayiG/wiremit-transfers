import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// The page always calls the API at /api/... In development (npm run dev) Vite forwards those
// calls to the API on port 8080; in Docker, nginx does the same job (see nginx.conf).
// Either way the browser only talks to one origin, so no CORS setup is needed.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 3000,
    proxy: {
      '/api': {
        target: 'http://localhost:8080',
        rewrite: (path) => path.replace(/^\/api/, ''),
      },
    },
  },
})