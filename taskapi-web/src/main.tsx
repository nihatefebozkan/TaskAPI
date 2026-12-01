import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import '@fontsource-variable/inter'
import './locales/i18n'
import './index.css'
import App from './App.tsx'
import { applyTheme } from './context/theme-mode'

// Renkler çizimden önce yazılır; sayfa yanlış temada yanıp sönmez.
applyTheme()

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)