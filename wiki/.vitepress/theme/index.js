import DefaultTheme from 'vitepress/theme'
import '@fontsource/jersey-10/latin-400.css'
import './style.css'
import Home from './Home.vue'

export default {
  extends: DefaultTheme,
  enhanceApp({app}) { app.component('WikiHome', Home) }
}
