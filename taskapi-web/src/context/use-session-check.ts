import { useCallback } from 'react'
import { getSession } from '../utils/auth'
import { useAuth } from './auth-context'

/**
 * İstek hatasından sonra oturumun hâlâ geçerli olup olmadığını tek yerden denetler.
 * Oturum düşmüşse çıkış akışını başlatır ve true döner; çağıran işlemi bırakır.
 */
export function useSessionCheck(onExpired?: () => void) {
  const { handleSessionExpired } = useAuth()
  const expire = onExpired ?? handleSessionExpired

  return useCallback(() => {
    if (getSession()) return false
    expire()
    return true
  }, [expire])
}
