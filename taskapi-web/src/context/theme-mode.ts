import { useSyncExternalStore } from 'react'
import { cssVariablesFor } from '../common/theme'
import type { ThemeMode } from '../common/theme'

export type ThemePreference = 'system' | 'light' | 'dark'

export const themePreferences: readonly ThemePreference[] = ['system', 'light', 'dark']

const storageKey = 'theme'
const darkQuery = typeof window !== 'undefined' && window.matchMedia
  ? window.matchMedia('(prefers-color-scheme: dark)')
  : null

export function isThemePreference(value: unknown): value is ThemePreference {
  return typeof value === 'string' && (themePreferences as readonly string[]).includes(value)
}

// Tercih tarayıcıda da saklanır: giriş ekranında ve sayfa ilk açılırken sunucuyu beklemeden doğru tema gelir.
function readPreference(): ThemePreference {
  try {
    const stored = localStorage.getItem(storageKey)
    return isThemePreference(stored) ? stored : 'system'
  } catch {
    return 'system'
  }
}

let preference: ThemePreference = readPreference()
let snapshot = ''
const listeners = new Set<() => void>()

function resolveMode(value: ThemePreference): ThemeMode {
  if (value === 'system') return darkQuery?.matches ? 'dark' : 'light'
  return value
}

/** Seçili temanın renklerini sayfa köküne yazar (CSS değişkenleri, data-theme, tarayıcı denetimlerinin rengi). */
export function applyTheme() {
  const mode = resolveMode(preference)
  const root = document.documentElement

  const variables = cssVariablesFor(mode)
  for (const [name, value] of Object.entries(variables)) {
    root.style.setProperty(name, value)
  }

  // index.html yüklenirken zemini satır içi stil olarak boyar; satır içi stil CSS'i ezdiği için
  // tema her değiştiğinde onu da güncellemezsek zemin ilk açılıştaki renkte (ör. sistem koyuysa siyah) kalır.
  root.style.background = variables['--app-bg']

  root.dataset.theme = mode
  root.style.colorScheme = mode
  snapshot = preference + ':' + mode
  listeners.forEach(listener => listener())
}

export function getThemePreference() {
  return preference
}

/** Tercihi değiştirir ve hemen uygular; sunucuya kaydetmek çağıranın işidir (bkz. theme-sync). */
export function setThemePreference(next: ThemePreference) {
  preference = next

  try {
    localStorage.setItem(storageKey, next)
  } catch {
    // Depolama engelliyse tercih yalnız bu sekmede geçerli olur.
  }

  applyTheme()
}

// "Sistem" seçiliyken işletim sistemi açık/koyu değiştirirse arayüz de değişir.
darkQuery?.addEventListener('change', () => {
  if (preference === 'system') applyTheme()
})

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}

/** Kullanıcının tercihi (system/light/dark) ve şu an uygulanan tema (light/dark). */
export function useThemeMode(): { preference: ThemePreference; mode: ThemeMode } {
  const value = useSyncExternalStore(subscribe, () => snapshot, () => snapshot)
  const [current, mode] = value.split(':') as [ThemePreference, ThemeMode]
  return { preference: current ?? 'system', mode: mode ?? 'light' }
}
