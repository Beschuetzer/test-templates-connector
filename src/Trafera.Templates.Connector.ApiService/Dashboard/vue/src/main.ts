import { createApp } from 'vue'
import { createPinia } from 'pinia'

import App from './App.vue'
import router from './router'

import 'unfonts.css'
import 'vuetify/styles'
import { createVuetify } from 'vuetify'
import * as components from 'vuetify/components'
import * as directives from 'vuetify/directives'
import { createRulesPlugin } from 'vuetify/labs/rules'
import '@mdi/font/css/materialdesignicons.css'

const vuetify = createVuetify({
  components,
  directives,
  theme: {
    defaultTheme: 'diceTheme',
    themes: {
      diceTheme: {
        dark: false,
        colors: {
          background: '#FFFFFF',
          'on-background': '#00aed7',
          surface: '#FFF',
          'on-surface': '#002540',
          primary: '#2D3351',
          'primary-darken-1': '#1f2338',
          secondary: '#EE5525',
          'secondary-darken-1': '#c93c10',
          error: '#B00020',
          info: '#00AED7',
          success: '#4CAF50',
          warning: '#EE5525',
        },
      },
    },
  },
})

const app = createApp(App)

app.use(createPinia())
app.use(router)
app.use(vuetify)
app.use(
  createRulesPlugin(
    {
      /* options */
    },
    vuetify.locale,
  ),
)

app.mount('#app')
