import { authenticatedRequest, getSession, refresh } from './auth'

/** Bir kullanıcının profil resmi: yoksa null. Aynı kullanıcı için tek istek gider (önbellek). */
type Entry = { url: string | null; request: Promise<string | null> | null }

const entries = new Map<string, Entry>()
const listeners = new Set<() => void>()
let version = 0

function notify() {
  version += 1
  listeners.forEach(listener => listener())
}

export function subscribeAvatars(listener: () => void) {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}

export function avatarsVersion() {
  return version
}

async function fetchAvatar(username: string, retried = false): Promise<string | null> {
  const baseUrl = String(import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')
  const token = getSession()?.accessToken
  if (!token) return null

  const response = await fetch(`${baseUrl}/api/User/Avatar?username=${encodeURIComponent(username)}`, {
    headers: { Authorization: `Bearer ${token}` },
  })

  if (response.status === 401 && !retried) {
    await refresh()
    return fetchAvatar(username, true)
  }

  if (response.status !== 200) return null
  return URL.createObjectURL(await response.blob())
}

/** Önbellekteki resim adresi; henüz yüklenmediyse yüklemeyi başlatır ve şimdilik null döner. */
export function avatarUrl(username: string): string | null {
  const entry = entries.get(username)
  if (entry) return entry.url

  const created: Entry = { url: null, request: null }
  entries.set(username, created)
  created.request = fetchAvatar(username)
    .catch(() => null)
    .then(url => {
      created.url = url
      created.request = null
      if (url) notify()
      return url
    })

  return null
}

/** Kullanıcının resmi değişti: önbellekten atılır, bir sonraki gösterimde yeniden alınır. */
export function invalidateAvatar(username: string) {
  const entry = entries.get(username)
  if (entry?.url) URL.revokeObjectURL(entry.url)
  entries.delete(username)
  notify()
}

export function uploadAvatar(file: File): Promise<boolean> {
  const body = new FormData()
  body.append('file', file)
  return authenticatedRequest<boolean>('api/User/Avatar', { method: 'POST', body })
}

export function deleteAvatar(): Promise<boolean> {
  return authenticatedRequest<boolean>('api/User/Avatar', { method: 'DELETE' })
}

export const avatarMaxBytes = 2 * 1024 * 1024
export const avatarTypes = ['image/jpeg', 'image/png', 'image/webp']
