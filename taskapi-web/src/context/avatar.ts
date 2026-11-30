import { useSyncExternalStore } from 'react'
import { avatarUrl, avatarsVersion, subscribeAvatars } from '../utils/avatar'

/** Kullanıcının profil resmi adresi; yoksa (ya da yükleniyorsa) null. Resim değişince yeniden çizer. */
export function useAvatarUrl(username: string | null | undefined): string | null {
  useSyncExternalStore(subscribeAvatars, avatarsVersion)
  return username ? avatarUrl(username) : null
}
