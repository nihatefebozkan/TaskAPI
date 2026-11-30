import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { changeCulture } from '../utils/auth'
import { useCurrentUser } from './current-user'

/**
 * Dil tercihi sunucuda tutulur ve erişim anahtarına "culture" olarak yazılır.
 * Girişte sunucudaki tercih uygulanır; kullanıcı dili değiştirince sunucuya kaydedilir.
 */
export function useCultureSync() {
  const { i18n } = useTranslation()
  const profile = useCurrentUser()
  const serverCulture = useRef<string | null>(null)

  useEffect(() => {
    if (!profile) {
      serverCulture.current = null
      return
    }

    if (serverCulture.current === null) {
      serverCulture.current = profile.culture
      if (profile.culture && i18n.resolvedLanguage !== profile.culture) {
        void i18n.changeLanguage(profile.culture)
      }
    }
  }, [profile, i18n])

  useEffect(() => {
    function onChange(language: string) {
      const culture = language.slice(0, 2)
      if (serverCulture.current === null || serverCulture.current === culture) return

      serverCulture.current = culture
      changeCulture(culture).catch(() => undefined)
    }

    i18n.on('languageChanged', onChange)
    return () => { i18n.off('languageChanged', onChange) }
  }, [i18n])
}
