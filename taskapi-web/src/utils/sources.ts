import type { SourceConnectInput, SourceFile, SourceStats, SourceStatus, SourceUpdates, TaskCommitList } from '../types/source'
import { authenticatedRequest, getSession, refresh } from './auth'

const apiBase = () => String(import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')

export function getSourceStatus(projectId: number, signal?: AbortSignal): Promise<SourceStatus> {
  return authenticatedRequest<SourceStatus>(`api/Source/Status?projectId=${projectId}`, { signal })
}

export function getSourceUpdates(projectId: number, signal?: AbortSignal): Promise<SourceUpdates> {
  return authenticatedRequest<SourceUpdates>(`api/Source/Updates?projectId=${projectId}`, { signal })
}

export function connectSource(input: SourceConnectInput): Promise<SourceStatus> {
  return authenticatedRequest<SourceStatus>('api/Source/Connect', {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export function disconnectSource(projectId: number): Promise<boolean> {
  return authenticatedRequest<boolean>(`api/Source/Disconnect?projectId=${projectId}`, { method: 'POST' })
}

export function refreshSource(projectId: number): Promise<SourceStatus> {
  return authenticatedRequest<SourceStatus>(`api/Source/Refresh?projectId=${projectId}`, { method: 'POST' })
}

/** "Güncellemeyi aldım": dalın şimdiki başı bu kullanıcı için görüldü sayılır. */
export function acknowledgeSource(projectId: number): Promise<SourceUpdates> {
  return authenticatedRequest<SourceUpdates>(`api/Source/Acknowledge?projectId=${projectId}`, { method: 'POST' })
}

export function getSourceFile(projectId: number, path: string, signal?: AbortSignal): Promise<SourceFile> {
  return authenticatedRequest<SourceFile>(`api/Source/File?projectId=${projectId}&path=${encodeURIComponent(path)}`, { signal })
}

/** Görev detayı → Commit'ler: mesajında görevin kodu (T-3) geçen commit'ler. */
export function getTaskCommits(taskId: number, signal?: AbortSignal): Promise<TaskCommitList> {
  return authenticatedRequest<TaskCommitList>(`api/Source/TaskCommits?taskId=${taskId}`, { signal })
}

/** days: 7, 30, 90 ya da 0 (tümü). */
export function getSourceStats(projectId: number, days: number, signal?: AbortSignal): Promise<SourceStats> {
  return authenticatedRequest<SourceStats>(`api/Source/Stats?projectId=${projectId}&days=${days}`, { signal })
}

/** Tanınmayan GitHub yazarını proje üyesine bağlar (userId null: bağı kaldırır). */
export function mapSourceAuthor(projectId: number, authorKey: string, userId: number | null): Promise<boolean> {
  return authenticatedRequest<boolean>('api/Source/MapAuthor', {
    method: 'POST',
    body: JSON.stringify({ projectId, authorKey, userId }),
  })
}

/** GitHub'ın webhook'u göndereceği adres (API'nin dışarıdan görünen adresi). */
export function webhookUrl(projectId: number) {
  return `${apiBase() || window.location.origin}/api/Source/Webhook/${projectId}`
}

/** Deponun son halini zip olarak indirir (yetkili istek, ardından tarayıcı indirmesi). */
export async function downloadSources(projectId: number, retried = false): Promise<void> {
  const token = getSession()?.accessToken
  const response = await fetch(`${apiBase()}/api/Source/Download?projectId=${projectId}`, {
    headers: token ? { Authorization: `Bearer ${token}` } : {},
  })

  if (response.status === 401 && !retried) {
    await refresh()
    return downloadSources(projectId, true)
  }

  if (!response.ok) throw new Error('DOWNLOAD_FAILED')

  const disposition = response.headers.get('Content-Disposition') ?? ''
  const match = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)
  const fileName = match ? decodeURIComponent(match[1]) : `project-${projectId}.zip`

  const url = URL.createObjectURL(await response.blob())
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  document.body.appendChild(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}
