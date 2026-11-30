import { useEffect, useState } from 'react'
import type { ProfileResponse } from '../types/auth'
import { getProfile } from '../utils/auth'
import { useAuth } from './auth-context'

// Aynı oturumda birden çok ekran (menü, pano) profili isterse tek istek gider.
let cache: { token: string; request: Promise<ProfileResponse> } | null = null

function loadProfile(token: string) {
  if (cache?.token !== token) {
    const request = getProfile()
    cache = { token, request }
    request.catch(() => { if (cache?.request === request) cache = null })
  }

  return cache.request
}

/** Giriş yapan kullanıcının profili (id, ad, dil); yüklenene kadar null. */
export function useCurrentUser(): ProfileResponse | null {
  const { session } = useAuth()
  const token = session?.accessToken ?? null
  const [loaded, setLoaded] = useState<ProfileResponse | null>(null)

  useEffect(() => {
    if (!token) return

    let active = true
    loadProfile(token)
      .then(profile => { if (active) setLoaded(profile) })
      .catch(() => undefined)

    return () => { active = false }
  }, [token])

  // Erişim anahtarı yenilense de kullanıcı aynıdır; yeni profil gelene kadar eskisi gösterilir.
  return token ? loaded : null
}

/** Giriş yapan kullanıcının adı; yüklenene kadar null. */
export function useCurrentUsername(): string | null {
  return useCurrentUser()?.username ?? null
}
