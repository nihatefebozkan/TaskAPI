import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import { HubConnectionState } from '@microsoft/signalr'
import type { HubConnection } from '@microsoft/signalr'
import { App } from 'antd'
import { useTranslation } from 'react-i18next'
import type { NotificationItem } from '../types/notification'
import { getNotifications, markAllNotificationsRead, markNotificationRead } from '../utils/notifications'
import { createNotificationConnection } from '../utils/realtime'
import { notificationText } from '../common/notification-text'
import { useAuth } from './auth-context'
import { NotificationsContext } from './notifications-context'

const changeDelayMs = 400

/** Oturum açıkken tek SignalR bağlantısı: kişisel bildirimler + açık panonun canlı değişiklikleri. */
export default function NotificationsProvider({ children }: { children: ReactNode }) {
  const { session } = useAuth()
  const signedIn = session !== null
  const { t } = useTranslation()
  const { notification } = App.useApp()
  const [items, setItems] = useState<NotificationItem[]>([])
  const [loaded, setLoaded] = useState(false)
  const connection = useRef<HubConnection | null>(null)
  const watchers = useRef(new Map<number, Set<() => void>>())
  const timers = useRef(new Map<number, number>())
  const translate = useRef(t)
  useEffect(() => { translate.current = t })

  const joinProject = useCallback((projectId: number) => {
    const hub = connection.current
    if (hub?.state === HubConnectionState.Connected) {
      hub.invoke('JoinProject', projectId).catch(() => undefined)
    }
  }, [])

  useEffect(() => {
    if (!signedIn) return

    const controller = new AbortController()
    getNotifications(controller.signal)
      .then(setItems)
      .catch(() => undefined)
      .finally(() => { if (!controller.signal.aborted) setLoaded(true) })

    const hub = createNotificationConnection()
    connection.current = hub

    hub.on('notification', (item: NotificationItem) => {
      setItems(current => [item, ...current.filter(existing => existing.id !== item.id)])
      const text = notificationText(item, translate.current)
      notification.info({ title: text.title, description: text.body, placement: 'bottomRight', duration: 5 })
    })

    hub.on('projectChanged', (projectId: number) => {
      // Art arda gelen değişiklikleri tek yenilemede toplar.
      window.clearTimeout(timers.current.get(projectId))
      timers.current.set(projectId, window.setTimeout(() => {
        watchers.current.get(projectId)?.forEach(callback => callback())
      }, changeDelayMs))
    })

    // Yeniden bağlanınca gruplar kaybolur; izlenen projelere tekrar katılınır.
    hub.onreconnected(() => {
      watchers.current.forEach((_, projectId) => joinProject(projectId))
      getNotifications().then(setItems).catch(() => undefined)
    })

    hub.start()
      .then(() => watchers.current.forEach((_, projectId) => joinProject(projectId)))
      .catch(() => undefined)

    const pending = timers.current
    return () => {
      controller.abort()
      pending.forEach(timer => window.clearTimeout(timer))
      pending.clear()
      connection.current = null
      void hub.stop()
    }
  }, [signedIn, notification, joinProject])

  const watchProject = useCallback((projectId: number, onChange: () => void) => {
    const set = watchers.current.get(projectId) ?? new Set<() => void>()
    const first = set.size === 0
    set.add(onChange)
    watchers.current.set(projectId, set)
    if (first) joinProject(projectId)

    return () => {
      set.delete(onChange)
      if (set.size > 0) return
      watchers.current.delete(projectId)
      const hub = connection.current
      if (hub?.state === HubConnectionState.Connected) {
        hub.invoke('LeaveProject', projectId).catch(() => undefined)
      }
    }
  }, [joinProject])

  const markRead = useCallback((id: number) => {
    setItems(current => current.map(item => (item.id === id ? { ...item, isRead: true } : item)))
    markNotificationRead(id).catch(() => undefined)
  }, [])

  const markAllRead = useCallback(() => {
    setItems(current => current.map(item => ({ ...item, isRead: true })))
    markAllNotificationsRead().catch(() => undefined)
  }, [])

  const value = useMemo(() => {
    // Çıkış yapılınca eski kullanıcının bildirimleri gösterilmez.
    const visible = signedIn ? items : []
    return {
    items: visible,
    unreadCount: visible.filter(item => !item.isRead).length,
    loading: signedIn && !loaded,
    markRead,
    markAllRead,
    watchProject,
  }
  }, [signedIn, items, loaded, markRead, markAllRead, watchProject])

  return <NotificationsContext.Provider value={value}>{children}</NotificationsContext.Provider>
}
