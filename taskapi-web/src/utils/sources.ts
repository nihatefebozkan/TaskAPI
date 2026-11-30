import type { ManifestEntry, SourceStatus, Submission, SubmissionDiff, SubmissionList, SubmissionPlan } from '../types/source'
import { authenticatedRequest, getSession, refresh } from './auth'

export const sourceMaxFileBytes = 20 * 1024 * 1024
export const sourceMaxTotalBytes = 200 * 1024 * 1024

// Yüklemeden önce tarayıcıda atlanan klasörler (sunucu ayrıca .gitignore'a göre süzer).
const skippedFolders = new Set(['node_modules', '.git', 'bin', 'obj', 'dist', 'build', '.vs', '.idea'])

export function getSourceStatus(projectId: number, signal?: AbortSignal): Promise<SourceStatus> {
  return authenticatedRequest<SourceStatus>(`api/Source/Status?projectId=${projectId}`, { signal })
}

export function syncSources(projectId: number): Promise<SourceStatus> {
  return authenticatedRequest<SourceStatus>(`api/Source/Sync?projectId=${projectId}`, { method: 'POST' })
}

/** Seçilen klasörden yüklenecek dosyalar: atlanan klasörler çıkarılır; göreli yol korunur. */
export function pickSourceFiles(list: FileList | File[]) {
  return Array.from(list).filter(file => {
    const parts = (file.webkitRelativePath || file.name).split('/')
    return !parts.slice(0, -1).some(part => skippedFolders.has(part))
  })
}

export function uploadSources(projectId: number, files: File[]): Promise<SourceStatus> {
  const body = new FormData()
  for (const file of files) body.append('files', file, file.webkitRelativePath || file.name)
  return authenticatedRequest<SourceStatus>(`api/Source/Upload?projectId=${projectId}`, { method: 'POST', body })
}

/** Senkronize edilen sürümü zip olarak indirir (yetkili istek, ardından tarayıcı indirmesi). */
export async function downloadSources(projectId: number, retried = false): Promise<void> {
  const baseUrl = String(import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '')
  const token = getSession()?.accessToken
  const response = await fetch(`${baseUrl}/api/Source/Download?projectId=${projectId}`, {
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

export function formatBytes(bytes: number, language: string) {
  const units = ['B', 'KB', 'MB', 'GB']
  let value = bytes
  let unit = 0
  while (value >= 1024 && unit < units.length - 1) {
    value /= 1024
    unit += 1
  }
  return `${value.toLocaleString(language, { maximumFractionDigits: unit === 0 ? 0 : 1 })} ${units[unit]}`
}

// ---------------- Teslim ----------------

/** Git'in dosya özeti: sha1("blob <boyut>\0" + içerik). Sunucu bununla değişmeyen dosyaları tanır. */
async function gitBlobSha(file: File): Promise<string> {
  const content = new Uint8Array(await file.arrayBuffer())
  const header = new TextEncoder().encode(`blob ${content.byteLength}\0`)
  const data = new Uint8Array(header.byteLength + content.byteLength)
  data.set(header, 0)
  data.set(content, header.byteLength)
  const digest = await crypto.subtle.digest('SHA-1', data)
  return Array.from(new Uint8Array(digest), byte => byte.toString(16).padStart(2, '0')).join('')
}

/** Teslime eklenecek dosya ve projedeki yolu. */
export type SelectedFile = { file: File; path: string }

function skipped(path: string) {
  return path.split('/').slice(0, -1).some(part => skippedFolders.has(part))
}

/** Klasör seçimi/bırakması: yollar klasör adıyla başlar; ortak kök atılır (sunucudaki yükleme ile aynı kural). */
export function stripCommonRoot(items: SelectedFile[]): SelectedFile[] {
  const first = items[0]?.path.split('/')[0]
  const common = first && items.every(item => item.path.includes('/') && item.path.startsWith(first + '/'))
  return common ? items.map(item => ({ ...item, path: item.path.slice(first.length + 1) })) : items
}

/** Dosya kutusundan seçilenler (klasör seçiminde göreli yol, tek dosyada dosya adı). */
export function fromFileList(list: FileList): SelectedFile[] {
  return Array.from(list)
    .map(file => ({ file, path: (file.webkitRelativePath || file.name).replace(/\\/g, '/') }))
    .filter(item => !skipped(item.path))
}

/** Sürükle-bırak: klasörler gezilir, yollar korunur. hasFolder: bırakılanlar arasında klasör var mı. */
export async function fromDrop(transfer: DataTransfer): Promise<{ items: SelectedFile[]; hasFolder: boolean }> {
  const entries = Array.from(transfer.items)
    .map(item => item.webkitGetAsEntry?.())
    .filter((entry): entry is FileSystemEntry => !!entry)
  const items: SelectedFile[] = []

  async function walk(entry: FileSystemEntry, prefix: string): Promise<void> {
    const path = prefix ? `${prefix}/${entry.name}` : entry.name
    if (entry.isFile) {
      const file = await new Promise<File>((resolve, reject) => (entry as FileSystemFileEntry).file(resolve, reject))
      if (!skipped(path)) items.push({ file, path })
      return
    }
    if (skippedFolders.has(entry.name)) return

    const reader = (entry as FileSystemDirectoryEntry).createReader()
    // readEntries parça parça döner; boş dönene kadar okunur.
    for (;;) {
      const batch = await new Promise<FileSystemEntry[]>((resolve, reject) => reader.readEntries(resolve, reject))
      if (batch.length === 0) break
      for (const child of batch) await walk(child, path)
    }
  }

  for (const entry of entries) await walk(entry, '')
  return { items, hasFolder: entries.some(entry => entry.isDirectory) }
}

export type PreparedFolder = { manifest: ManifestEntry[]; byPath: Map<string, File> }

/** Seçilen dosyaların özet listesi; onProgress hesaplanan dosya sayısını bildirir. */
export async function buildManifest(items: SelectedFile[], onProgress?: (done: number, total: number) => void): Promise<PreparedFolder> {
  const manifest: ManifestEntry[] = []
  const byPath = new Map<string, File>()

  for (let index = 0; index < items.length; index++) {
    const path = items[index].path.trim().replace(/^\/+/, '')
    manifest.push({ path, sha: await gitBlobSha(items[index].file) })
    byPath.set(path, items[index].file)
    onProgress?.(index + 1, items.length)
  }

  return { manifest, byPath }
}

export function getSubmissions(taskId: number, signal?: AbortSignal): Promise<SubmissionList> {
  return authenticatedRequest<SubmissionList>(`api/Source/Submissions?taskId=${taskId}`, { signal })
}

export function prepareSubmission(taskId: number, files: ManifestEntry[], partial: boolean, scopes: string[]): Promise<SubmissionPlan> {
  return authenticatedRequest<SubmissionPlan>('api/Source/PrepareSubmission', {
    method: 'POST',
    body: JSON.stringify({ taskId, files, partial, scopes }),
  })
}

/** Klasör grubu: seçilen/bırakılan klasör, projede hangi klasörün yerine geçeceği (target) ve içindeki dosyalar. */
export type FolderGroup = { root: string; target: string; items: SelectedFile[] }

/** Seçilenleri en üst klasöre göre gruplar; her grup için projedeki yeri tahmin edilir. */
export function groupFolders(items: SelectedFile[], knownPaths: string[]): { groups: FolderGroup[]; wholeProject: boolean } {
  const byRoot = new Map<string, SelectedFile[]>()
  for (const item of items) {
    const [root, ...rest] = item.path.split('/')
    if (rest.length === 0) continue
    const list = byRoot.get(root) ?? []
    list.push({ file: item.file, path: rest.join('/') })
    byRoot.set(root, list)
  }

  const known = new Set(knownPaths)
  const directories = new Set<string>()
  for (const path of knownPaths) {
    const parts = path.split('/')
    for (let index = 1; index < parts.length; index++) directories.add(parts.slice(0, index).join('/'))
  }

  const groups = [...byRoot.entries()].map(([root, list]) => {
    const candidates = [...directories].filter(dir => dir === root || dir.endsWith('/' + root))
    const best = candidates
      .map(dir => ({ dir, hits: list.filter(item => known.has(`${dir}/${item.path}`)).length }))
      .sort((a, b) => b.hits - a.hits)[0]
    return { root, target: best && best.hits > 0 ? best.dir : candidates.length === 1 ? candidates[0] : root, items: list }
  })

  // Tek klasör bırakıldıysa ve içindekiler projenin kökündeki dosyalarla örtüşüyorsa projenin tamamıdır.
  const single = groups.length === 1 ? groups[0] : null
  const rootHits = single ? single.items.filter(item => known.has(item.path)).length : 0
  const scopedHits = single ? single.items.filter(item => known.has(`${single.target}/${item.path}`)).length : 0
  return { groups, wholeProject: single !== null && rootHits > 0 && rootHits >= scopedHits }
}

export function submitTask(
  taskId: number, note: string, folder: PreparedFolder, needed: string[], partial: boolean, scopes: string[],
): Promise<Submission> {
  const body = new FormData()
  body.append('note', note)
  body.append('partial', partial ? 'true' : 'false')
  body.append('scopes', JSON.stringify(scopes))
  body.append('manifest', JSON.stringify(folder.manifest))
  for (const path of needed) {
    const file = folder.byPath.get(path)
    if (file) body.append('files', file, path)
  }
  return authenticatedRequest<Submission>(`api/Source/Submit?taskId=${taskId}`, { method: 'POST', body })
}

export function getSubmissionDiff(submissionId: number, signal?: AbortSignal): Promise<SubmissionDiff> {
  return authenticatedRequest<SubmissionDiff>(`api/Source/Diff?submissionId=${submissionId}`, { signal })
}

export function approveSubmission(submissionId: number, note: string): Promise<Submission> {
  return authenticatedRequest<Submission>(
    `api/Source/Approve?submissionId=${submissionId}&note=${encodeURIComponent(note)}`, { method: 'POST' })
}

export function rejectSubmission(submissionId: number, note: string): Promise<Submission> {
  return authenticatedRequest<Submission>(
    `api/Source/Reject?submissionId=${submissionId}&note=${encodeURIComponent(note)}`, { method: 'POST' })
}
