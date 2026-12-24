import { fileURLToPath, URL } from 'node:url';
import tailwindcss from '@tailwindcss/vite';
import basicSsl from '@vitejs/plugin-basic-ssl';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';
import { bootScript } from './bootScript';
import { developmentEntry } from './developmentEntry';

export default defineConfig({
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  plugins: [
    developmentEntry(),
    react(),
    tailwindcss(),
    bootScript({
      learner: {
        '': ['app/LearnerPortal.tsx'],
        '/learning/treinamentos/': ['learning/TrainingPage.tsx'],
        '/learning/tracks/': ['learning/LearningTrackPage.tsx'],
      },
      management: {
        '': ['app/ManagementPortal.tsx'],
        '/admin/': ['shell/CompanyAdminNav.tsx'],
        '/admin/dashboard': ['TenantLearningDashboardPage.tsx'],
        '/platform': ['OperationNav.tsx', 'PlatformHomePage.tsx'],
        '/platform/': ['OperationNav.tsx'],
      },
    }),
    basicSsl({
      certDir: 'node_modules/.vite/basic-ssl-demo',
      domains: [
        'localhost',
        '*.localhost',
        'ops.localhost',
        ...['microsoft', 'google', 'amazon', 'apple', 'meta', 'oracle', 'ibm', 'netflix', 'adobe', 'salesforce']
          .map((company) => `${company}-demo.localhost`),
      ],
    }),
  ],
  // the same browsers Vite 7 aims at by default, written down so that a new version of Vite does not drop one unnoticed
  build: { target: 'baseline-widely-available' },
  // the 3D of the participant's home loads on demand: prepared at start, the dev server never has to stop and
  // re-prepare it in the middle of a visit (which made that first load fail)
  optimizeDeps: { include: ['three', 'three/examples/jsm/loaders/GLTFLoader.js'] },
  server: {
    host: '0.0.0.0',
    port: 5173,
    strictPort: true,
    allowedHosts: ['localhost', '.localhost'],
    proxy: {
      '/api': {
        target: process.env.SIPAT_API_TARGET ?? 'http://localhost:8080',
        changeOrigin: false,
        secure: false,
        configure(proxy) {
          proxy.on('proxyReq', (proxyRequest) => {
            proxyRequest.setHeader('X-Forwarded-Proto', 'https');
          });
        },
      },
    },
  },
  test: {
    environment: 'jsdom',
    // more than one wait for the screen (test/setup.ts) fits in a test, and in what prepares it: the pages load there on demand
    testTimeout: 30_000,
    hookTimeout: 30_000,
    setupFiles: './src/test/setup.ts',
    css: true,
  },
});
