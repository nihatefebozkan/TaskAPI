import type { TaskAttachment } from '../types/comment'
import { authenticatedRequest, getSession, refresh } from './auth'

export const attachmentMaxBytes = 25 * 1024 * 1024

export function getAttachments(taskId: number, signal?: AbortSignal): Promise<TaskAttachment[]> {
  return authenticatedRequest<TaskAttachment[]>(`api/Attachment/GetAll?taskId=${taskId}`, { signal })
}

export function uploadAttachment(taskId: number, file: File): Promise<TaskAttachment> {
  const body = new FormData()
  body.append('file', file, file.name)
  return authenticatedRequest<TaskAttachment>(`api/Attachment/Upload?taskId=${taskId}`, { method: 'POST', body })
}

export function deleteAttachment(id: number): Promise<boolean> {
  return authenticatedRequest<boolean>(`api/Attachment/Delete?id=${id}`, { method: 'DELETE' })
}

/** Eki yetkili istekle alır ve tarayıcı indirmesi başlatır. */
export async function downloadAttachment(attachment: TaskAttachment, retried = false): Promise<void> {
  const baseUrl = String(import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')
  const token = getSession()?.accessToken
  const response = await fetch(`${baseUrl}/api/Attachment/Download?id=${attachment.id}`, {
    headers: token ? { Authorization: `Bearer ${token}` } : {},
  })

  if (response.status === 401 && !retried) {
    await refresh()
    return downloadAttachment(attachment, true)
  }

  if (!response.ok) throw new Error('DOWNLOAD_FAILED')

  const url = URL.createObjectURL(await response.blob())
  const link = document.createElement('a')
  link.href = url
  link.download = attachment.fileName
  document.body.appendChild(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}
