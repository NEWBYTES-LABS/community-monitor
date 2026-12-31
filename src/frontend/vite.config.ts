import { loadEnv } from 'vite';
import { defineConfig, type Plugin } from 'vitest/config';
import react from '@vitejs/plugin-react';

const HTML_ENTITIES: Record<string, string> = {
  '&': '&amp;',
  '<': '&lt;',
  '>': '&gt;',
  '"': '&quot;',
  "'": '&#39;',
};

const htmlEscape = (value: string) => value.replace(/[&<>"']/g, (c) => HTML_ENTITIES[c]);

const JSON_ENTITIES: Record<string, string> = {
  '<': String.raw`\u003c`,
  '>': String.raw`\u003e`,
  '&': String.raw`\u0026`,
};

const jsonEscape = (value: string) =>
  JSON.stringify(value)
    .slice(1, -1)
    .replace(/[<>&]/g, (c) => JSON_ENTITIES[c]);

const HEX_COLOR_RE = /^#[0-9a-fA-F]{6}$/;
const CURRENCY_RE = /^[A-Z]{3}$/;

const devHtmlPlaceholders = (env: Record<string, string | undefined>): Plugin => {
  const appName = env.VITE_APP_NAME?.trim() || 'Community Monitor';
  const locality = env.VITE_LOCALITY_NAME?.trim() || '';
  const rawThemeColor = env.VITE_THEME_PRIMARY_COLOR?.trim() || '';
  const themeColor = HEX_COLOR_RE.test(rawThemeColor) ? rawThemeColor : '#8c52ff';
  const rawCurrency = env.VITE_CURRENCY?.trim().toUpperCase() || '';
  const currency = CURRENCY_RE.test(rawCurrency) ? rawCurrency : 'USD';
  const appDescription = locality
    ? `Reporta y sigue incidencias urbanas de ${locality} en el mapa: baches, alumbrado, basura y más.`
    : 'Reporta y sigue incidencias urbanas en el mapa: baches, alumbrado, basura y más.';
  const tokens: Record<string, string> = {
    __APP_NAME_JSON__: jsonEscape(appName),
    __APP_NAME__: htmlEscape(appName),
    __APP_DESCRIPTION__: htmlEscape(appDescription),
    __THEME_COLOR__: htmlEscape(themeColor),
    __PRICE_CURRENCY__: jsonEscape(currency),
  };
  return {
    name: 'dev-html-placeholders',
    apply: 'serve',
    transformIndexHtml: (html) =>
      html.replace(
        /__(?:APP_NAME_JSON|APP_NAME|APP_DESCRIPTION|THEME_COLOR|PRICE_CURRENCY)__/g,
        (token) => tokens[token],
      ),
  };
};

export default defineConfig(({ mode }) => ({
  plugins: [react(), devHtmlPlaceholders({ ...loadEnv(mode, process.cwd()), ...process.env })],
  build: {
    cssTarget: ['chrome80', 'edge80', 'firefox78', 'safari13'],
  },
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:18090',
        changeOrigin: true,
      },
    },
  },
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: './src/test/setup.ts',
    coverage: {
      provider: 'v8',
      reporter: ['text-summary', ['lcov', { projectRoot: '../..' }]],
      reportsDirectory: 'coverage',
      exclude: [
        'src/test/**',
        '**/*.test.*',
        'src/main.tsx',
        'src/vite-env.d.ts',
        'src/components/**',
        'src/layout/**',
        'src/map/**',
        'src/pages/**',
        'src/auth/**',
        'src/theme/**',
        'src/pwa/**',
        'src/api/**',
        'src/utils/image.ts',
        'src/utils/recaptcha.ts',
        'src/legal/LegalDoc.tsx',
      ],
    },
  },
}));
