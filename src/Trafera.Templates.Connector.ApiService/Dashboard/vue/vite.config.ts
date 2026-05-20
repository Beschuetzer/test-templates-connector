import { fileURLToPath, URL } from 'node:url'

import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import vuetify from 'vite-plugin-vuetify'
import vueDevTools from 'vite-plugin-vue-devtools'
import ViteFonts from 'unplugin-fonts/vite'
import postBuildCommands from './postbuild.js'

export default defineConfig({
  plugins: [
    vue(),
    vueDevTools(),
    {
      name: 'postbuild-commands',
      closeBundle: async () => {
        await postBuildCommands() // run during closeBundle hook. https://rollupjs.org/guide/en/#closebundle
      },
    },
    vuetify({
      styles: {
        configFile: 'src/styles/settings.scss',
      },
    }),
    ViteFonts({
      fontsource: {
        families: [
          {
            name: 'Poppins',
            weights: [100, 300, 400, 500, 700, 900],
            styles: ['normal', 'italic'],
          },
        ],
      },
    }),
  ],
  build: {
    rollupOptions: {
      treeshake: false,
    },
    outDir: '../../wwwroot/vue',
  },
  base: '/vue/',
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
})
