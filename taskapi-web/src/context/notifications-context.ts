import { createContext, useContext, useEffect, useRef } from 'react'
import type { NotificationItem } from '../types/notification'

export type NotificationsContextValue = {
  items: NotificationItem[]
  unreadCount: number
  loading: boolean
  markRead: (id: number) => void
  markAllRead: () => void
  /** Pano açıkken projenin değişikliklerine abone olur; dönen fonksiyon aboneliği bitirir. */
  watchProject: (projectId: number, onChange: () => void) => () => void
}

export const NotificationsContext = createContext<NotificationsContextValue | null>(null)

export function useNotifications(): NotificationsContextValue | null {
  return useContext(NotificationsContext)
}

/** Başka biri projede değişiklik yapınca onChange çağrılır (pano canlı yenileme). */
export function useProjectChanges(projectId: number, onChange: () => void) {
  const context = useNotifications()
  const callback = useRef(onChange)
  useEffect(() => { callback.current = onChange })

  const watchProject = context?.watchProject
  useEffect(() => {
    if (!watchProject || !Number.isInteger(projectId) || projectId <= 0) return
    return watchProject(projectId, () => callback.current())
  }, [watchProject, projectId])
}
