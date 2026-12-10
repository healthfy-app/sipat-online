import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// The public site of SIPAT Online (sipatonline.com): the landing page and the checkout. It is an app of its own, built
// and shipped apart from the platform (src/Web), so that each changes on its own.
export default defineConfig({
  plugins: [react(), tailwindcss()],
  // 5190 is the site's image in Docker (.\docker-local.ps1 site); the live server sits next to it
  server: { host: '0.0.0.0', port: 5191, strictPort: true },
  preview: { port: 5191, strictPort: true },
});
