import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react-swc';
import path from 'path';
import type { Plugin } from 'vite';

// Preloads the Latin variable font files so hero text does not wait on the
// stylesheet to discover them. Other subsets load only if a page needs them.
const preloadLatinFonts = (): Plugin => ({
  name: 'preload-latin-fonts',
  apply: 'build',
  transformIndexHtml: {
    order: 'post',
    handler(_html, ctx) {
      return Object.keys(ctx.bundle ?? {})
        .filter((file) =>
          /\/(inter|outfit)-latin-wght-normal-[^/]+\.woff2$/.test(file)
        )
        .map((file) => ({
          tag: 'link',
          attrs: {
            rel: 'preload',
            as: 'font',
            type: 'font/woff2',
            href: `/${file}`,
            crossorigin: '',
          },
          injectTo: 'head' as const,
        }));
    },
  },
});

export default defineConfig(({ mode }) => ({
  server: {
    host: '::',
    port: 8081,
    // The Ask API (dotnet run --project api/src/PortfolioAsk.Api) listens on 5090.
    proxy: {
      '/api': 'http://localhost:5090',
    },
  },
  // vite preview serves the built site to Playwright, which stubs /api itself.
  preview: { proxy: {} },
  // The prerendered footer's year; the client hydrates with it, then shows the current year (Footer.tsx).
  define: { __BUILD_YEAR__: JSON.stringify(new Date().getFullYear()) },
  plugins: [react(), preloadLatinFonts()],
  resolve: {
    alias: {
      '@': path.resolve(import.meta.dirname, './src'),
    },
  },
  build: {
    cssCodeSplit: true,
    chunkSizeWarningLimit: 500,
    rolldownOptions: {
      output: {
        manualChunks(id) {
          if (!id.includes('/node_modules/')) return undefined;
          if (/\/node_modules\/(react|react-dom|scheduler)\//.test(id))
            return 'vendor-react';
          if (/\/node_modules\/(react-router|react-router-dom)\//.test(id))
            return 'vendor-router';
          if (
            /\/node_modules\/(@radix-ui\/react-slot|class-variance-authority|clsx|tailwind-merge)\//.test(
              id
            )
          )
            return 'vendor-ui';
          return undefined;
        },
      },
    },
    minify: 'terser',
    terserOptions: {
      compress: {
        drop_console: mode === 'production',
        drop_debugger: mode === 'production',
      },
    },
  },
  test: {
    include: ['src/**/*.{test,spec}.{ts,tsx}'],
    environment: 'jsdom',
    globals: true,
    setupFiles: './src/setupTests.ts',
    coverage: {
      provider: 'v8',
      reporter: ['text', 'lcov'],
      all: true,
      include: ['src/**/*.{ts,tsx}'],
      exclude: [
        'src/setupTests.ts',
        'src/main.tsx',
        'src/vite-env.d.ts',
        'src/assets/**/*',
        'src/components/shared/**/*',
      ],
      thresholds: {
        lines: 67,
        statements: 66,
        functions: 64,
        branches: 64,
      },
    },
  },
}));
