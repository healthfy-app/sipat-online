/// <reference types="vitest/config" />
import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// The public site of SIPAT Online (sipatonline.com): the landing page and the checkout. It is an app of its own, built
// and shipped apart from the platform (src/Web), so that each changes on its own.
export default defineConfig({
  plugins: [react(), tailwindcss()],
  // the oldest browsers it opens in: the phone somebody already has. Vite's own list moves forward with each version of Vite,
  // this one when somebody decides to
  build: { target: ['chrome107', 'edge107', 'firefox104', 'safari16'] },
  // 5190 is the site's image in Docker (.\docker-local.ps1 site); the live server sits next to it
  server: {
    host: '0.0.0.0', port: 5191, strictPort: true,
    // the quotes and the orders go to the API of docker-local.ps1, as the nginx in front of the site sends them
    proxy: { '/api/site': { target: { protocol: 'http:', host: 'localhost', port: 8088 } } },
  },
  preview: { port: 5191, strictPort: true },
  // a test holds the colours of the quote's PDF against the theme
  test: { css: true },
});
