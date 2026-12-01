import { useEffect, useRef } from 'react'
import { changeTheme, getSession } from '../utils/auth'
import { useCurrentUser } from './current-user'
import { getThemePreference, isThemePreference, setThemePreference } from './theme-mode'
import type { ThemePreference } from './theme-mode'

/**
 * Tema tercihi hesapta tutulur (dil tercihi gibi).
 * Girişte sunucudaki tercih uygulanır; başka cihazda seçilen tema buraya da gelir.
 */
export function useThemeSync() {
  const profile = useCurrentUser()
  const appliedFor = useRef<number | null>(null)

  useEffect(() => {
    if (!profile) {
      appliedFor.current = null
      return
    }

    if (appliedFor.current === profile.id) return
    appliedFor.current = profile.id

    if (isThemePreference(profile.theme) && profile.theme !== getThemePreference()) {
      setThemePreference(profile.theme)
    }
  }, [profile])
}

/** Kullanıcı tema seçince: hemen uygulanır, oturum açıksa hesaba da kaydedilir. */
export function chooseTheme(next: ThemePreference) {
  setThemePreference(next)

  if (getSession()) {
    changeTheme(next).catch(() => undefined)
  }
}
