/// <reference types="vitest/config" />
import { svelte } from '@sveltejs/vite-plugin-svelte'
import tailwindcss from '@tailwindcss/vite'
import { svelteTesting } from '@testing-library/svelte/vite'
import { defineConfig, type Plugin } from 'vite'

// Spec 9: surum derlemesinde birebir uygulanan icerik guvenlik politikasi. Disari tek baglanti: saat kartindaki
// hava durumu icin Open-Meteo'nun iki adresi (yalnizca sehir adi ve koordinat gider).
export const CSP =
  "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src https://geocoding-api.open-meteo.com https://api.open-meteo.com"

function cspPlugin(): Plugin {
  return {
    name: 'godbless-csp',
    apply: 'build',
    transformIndexHtml: (html) =>
      html.replace('<head>', `<head>\n    <meta http-equiv="Content-Security-Policy" content="${CSP}" />`),
  }
}

export default defineConfig({
  base: './',
  plugins: [svelte(), svelteTesting(), tailwindcss(), cspPlugin()],
  // YENILIKLER.md depo kokunden okunur.
  server: { fs: { allow: ['..'] } },
  build: { outDir: 'dist' },
  test: {
    environment: 'jsdom',
    // jsdom dosya basina yeniden kurulmaz (35 sn yerine 9 sn); dosyalar yine birbirinden ayridir.
    pool: 'vmThreads',
    include: ['src/**/*.test.ts'],
    setupFiles: ['src/test/setup.ts'],
  },
})
