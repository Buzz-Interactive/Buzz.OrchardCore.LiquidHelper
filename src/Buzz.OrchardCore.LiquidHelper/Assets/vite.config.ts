import { defineConfig } from 'vite';
import { resolve } from 'path';

export default defineConfig(({ mode }) => ({
  resolve: {
    alias: {
      // Use the ESM bundler build which includes the runtime compiler.
      // Required because liquid-helper uses inline template strings.
      vue: 'vue/dist/vue.esm-bundler.js',
    },
  },
  define: {
    // Lib mode doesn't replace process.env.NODE_ENV automatically.
    'process.env.NODE_ENV': JSON.stringify(mode),
    // Vue 3 feature flags required by the ESM bundler build.
    __VUE_OPTIONS_API__: JSON.stringify(true),
    __VUE_PROD_DEVTOOLS__: JSON.stringify(false),
    __VUE_PROD_HYDRATION_MISMATCH_DETAILS__: JSON.stringify(false),
  },
  build: {
    lib: {
      entry: resolve(__dirname, 'src/liquid-helper.ts'),
      name: 'LiquidHelper',
      formats: ['iife'],
      fileName: () =>
        mode === 'production' ? 'liquid-helper.min.js' : 'liquid-helper.js',
    },
    outDir: resolve(__dirname, '../wwwroot/Scripts'),
    emptyOutDir: false,
    minify: mode === 'production' ? 'esbuild' : false,
    sourcemap: mode !== 'production',
  },
}));
