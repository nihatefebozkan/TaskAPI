import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import type { HubConnection } from '@microsoft/signalr'
import { getSession, refresh } from './auth'

const refreshMarginMs = 30_000

function tokenExpiresSoon(token: string) {
  try {
    const part = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
    const payload = JSON.parse(atob(part.padEnd(Math.ceil(part.length / 4) * 4, '='))) as { exp?: number }
    return !payload.exp || payload.exp * 1000 - Date.now() < refreshMarginMs
  } catch {
    return true
  }
}

/** Bildirim hub'ı bağlantısı; her (yeniden) bağlanmada geçerli erişim anahtarı verilir. */
export function createNotificationConnection(): HubConnection {
  const baseUrl = String(import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

  return new HubConnectionBuilder()
    .withUrl(`${baseUrl}/hubs/notifications`, {
      accessTokenFactory: async () => {
        const token = getSession()?.accessToken
        if (!token || tokenExpiresSoon(token)) await refresh()
        return getSession()?.accessToken ?? ''
      },
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build()
}
