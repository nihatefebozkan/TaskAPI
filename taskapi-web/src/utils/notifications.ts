import type { NotificationItem } from '../types/notification'
import { authenticatedRequest } from './auth'

export function getNotifications(signal?: AbortSignal): Promise<NotificationItem[]> {
  return authenticatedRequest<NotificationItem[]>('api/Notification/Mine', { signal })
}

export function markNotificationRead(id: number): Promise<boolean> {
  return authenticatedRequest<boolean>(`api/Notification/MarkRead?id=${id}`, { method: 'POST' })
}

export function markAllNotificationsRead(): Promise<number> {
  return authenticatedRequest<number>('api/Notification/MarkAllRead', { method: 'POST' })
}
