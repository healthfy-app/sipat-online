import { fileURLToPath, URL } from 'node:url';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// The Libras bench: the player with subtitles and the avatar, to measure and to look at (see playground/libras-lab.tsx).
// LIBRAS_LAB_MEDIA is the folder with teste.mp4, legendas.pt-BR.vtt and libras.vtt; SIPAT_LIBRAS_TARGET is where the
// Libras service answers (src/Web/SipatLibras, "Rodar sozinho" in its README).
export default defineConfig({
  root: fileURLToPath(new URL('./playground', import.meta.url)),
  publicDir: process.env.LIBRAS_LAB_MEDIA ?? false,
  plugins: [react()],
  server: {
    host: '127.0.0.1',
    port: Number(process.env.LIBRAS_LAB_PORT ?? 5197),
    strictPort: true,
    proxy: { '/libras/': { target: process.env.SIPAT_LIBRAS_TARGET ?? 'http://127.0.0.1:8089', changeOrigin: true } },
  },
});
