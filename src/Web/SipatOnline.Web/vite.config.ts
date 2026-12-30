import { fileURLToPath, URL } from 'node:url';
import tailwindcss from '@tailwindcss/vite';
import basicSsl from '@vitejs/plugin-basic-ssl';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';
import { bootScript } from './bootScript.ts';
import { codeGroups } from './codeGroups.ts';
import { developmentEntry } from './developmentEntry.ts';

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
        '/learning/treinamentos/': ['learning/training/TrainingPage.tsx'],
        '/learning/tracks/': ['learning/LearningTrackPage.tsx'],
      },
      management: {
        '': ['app/ManagementPortal.tsx'],
        '/admin/': ['shell/CompanyAdminNav.tsx'],
        '/admin/dashboard': ['dashboard/TenantLearningDashboardPage.tsx'],
        '/platform': ['shell/OperationNav.tsx', 'companies/list/CompaniesPage.tsx'],
        '/platform/': ['shell/OperationNav.tsx'],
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
  // the oldest browsers it opens in: the phone somebody already has. Vite's own list moves forward with each version of Vite,
  // this one when somebody decides to
  build: {
    target: ['chrome107', 'edge107', 'firefox104', 'safari16'],
    rolldownOptions: { output: { codeSplitting: { groups: codeGroups } } },
  },
  // what looks at the camera in the games runs away from the page, as a module
  worker: { format: 'es' },
  // the 3D of the participant's home loads on demand: prepared at start, the dev server never has to stop and
  // re-prepare it in the middle of a visit (which made that first load fail). The vision of the games comes as it is:
  // prepared, it would lose the address of its own files
  optimizeDeps: { include: ['three', 'three/examples/jsm/loaders/GLTFLoader.js'], exclude: ['@mediapipe/tasks-vision'] },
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
