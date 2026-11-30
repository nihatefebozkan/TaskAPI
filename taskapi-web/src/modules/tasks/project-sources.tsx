import { useEffect, useMemo, useRef, useState } from 'react'
import type { InputHTMLAttributes } from 'react'
import {
  CheckCircleOutlined, CloudDownloadOutlined, CloudUploadOutlined, FileOutlined, FolderOutlined, HomeOutlined, RightOutlined,
  RollbackOutlined, SyncOutlined,
} from '@ant-design/icons'
import { Alert, Button, Input, Skeleton, Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import { EmptyState, NoticeStack, Panel } from '../../components'
import type { SourceEntry as SourceFile, SourceStatus } from '../../types/source'
import {
  downloadSources, formatBytes, getSourceStatus, pickSourceFiles, sourceMaxFileBytes, sourceMaxTotalBytes,
  syncSources, uploadSources,
} from '../../utils/sources'
import { formatDate } from '../../utils/date'
import { getErrorKey } from '../../utils/errors'

type ProjectSourcesProps = {
  projectId: number
  isClosed: boolean
  reloadKey: number
}

// Klasör seçimi standart dışı özniteliklerle yapılır (bütün güncel tarayıcılar destekler).
const folderInputProps = { webkitdirectory: '', directory: '' } as InputHTMLAttributes<HTMLInputElement>

type FolderEntry = { kind: 'folder'; name: string; path: string; count: number; size: number }
type FileEntry = { kind: 'file'; name: string; path: string; size: number }

/** Düz dosya listesinden bir klasörün doğrudan içeriği: önce klasörler, sonra dosyalar (ada göre). */
function listFolder(files: SourceFile[], dir: string, language: string) {
  const prefix = dir ? dir + '/' : ''
  const folders = new Map<string, FolderEntry>()
  const entries: FileEntry[] = []

  for (const file of files) {
    if (!file.path.startsWith(prefix)) continue
    const rest = file.path.slice(prefix.length)
    const slash = rest.indexOf('/')

    if (slash === -1) {
      entries.push({ kind: 'file', name: rest, path: file.path, size: file.size })
      continue
    }

    const name = rest.slice(0, slash)
    const folder = folders.get(name) ?? { kind: 'folder', name, path: prefix + name, count: 0, size: 0 }
    folder.count += 1
    folder.size += file.size
    folders.set(name, folder)
  }

  const byName = (a: { name: string }, b: { name: string }) => a.name.localeCompare(b.name, language, { sensitivity: 'base' })
  return [...[...folders.values()].sort(byName), ...entries.sort(byName)]
}

/** Proje sayfası → Kaynaklar: yönetici klasör yükler; herkes senkronize edip o sürümü indirir. */
export default function ProjectSources({ projectId, isClosed, reloadKey }: ProjectSourcesProps) {
  const { t, i18n } = useTranslation()
  const language = i18n.resolvedLanguage ?? 'tr'
  const [status, setStatus] = useState<SourceStatus | null>(null)
  const [busy, setBusy] = useState<'upload' | 'sync' | 'download' | null>(null)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [successKey, setSuccessKey] = useState<string | null>(null)
  const [search, setSearch] = useState('')
  const [dir, setDir] = useState('')
  const [tooLarge, setTooLarge] = useState<string[]>([])
  const folderInput = useRef<HTMLInputElement>(null)
  const mounted = useRef(true)

  useEffect(() => {
    mounted.current = true
    const controller = new AbortController()

    getSourceStatus(projectId, controller.signal)
      .then(result => { setStatus(result); setDir('') })
      .catch(error => { if (!controller.signal.aborted) setErrorKey(getErrorKey(error)) })

    return () => {
      mounted.current = false
      controller.abort()
    }
  }, [projectId, reloadKey])

  async function run(kind: 'upload' | 'sync' | 'download', action: () => Promise<void>, doneKey: string) {
    if (busy) return
    setBusy(kind)
    setErrorKey(null)
    setTooLarge([])
    setSuccessKey(null)
    try {
      await action()
      if (mounted.current) setSuccessKey(doneKey)
    } catch (error) {
      if (mounted.current) setErrorKey(getErrorKey(error))
    } finally {
      if (mounted.current) setBusy(null)
    }
  }

  function upload(list: FileList | null) {
    if (!list || list.length === 0) return
    const files = pickSourceFiles(list)
    if (folderInput.current) folderInput.current.value = ''

    // Sınırı aşan dosyalar adıyla gösterilir; kullanıcı hangisini çıkaracağını bilir.
    const oversized = files.filter(file => file.size > sourceMaxFileBytes)
    if (oversized.length > 0) {
      setTooLarge(oversized.map(file => file.webkitRelativePath || file.name))
      setErrorKey('sources.fileTooLargeNamed')
      return
    }
    if (files.reduce((sum, file) => sum + file.size, 0) > sourceMaxTotalBytes) { setErrorKey('sources.totalTooLarge'); return }
    if (files.length === 0) { setErrorKey('errors.sourceEmpty'); return }

    void run('upload', async () => {
      const result = await uploadSources(projectId, files)
      if (mounted.current) setStatus(result)
    }, 'sources.uploaded')
  }

  const errorTitle = errorKey && t(errorKey, {
    names: tooLarge.slice(0, 3).join(', ') + (tooLarge.length > 3 ? ' …' : ''),
    count: tooLarge.length,
  })

  if (!status) {
    return errorKey
      ? <NoticeStack notices={[{ type: 'error', title: errorTitle }]} />
      : <Panel><Skeleton active paragraph={{ rows: 5 }} /></Panel>
  }

  const query = search.trim().toLocaleLowerCase(language)
  const matches = query ? status.files.filter(file => file.path.toLocaleLowerCase(language).includes(query)) : []
  const crumbs = dir ? dir.split('/') : []

  return (
    <div className="project-sources">
      <input
        ref={folderInput}
        type="file"
        multiple
        hidden
        {...folderInputProps}
        onChange={event => upload(event.target.files)}
      />

      <NoticeStack notices={[
        errorKey && { type: 'error', title: errorTitle },
        successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
      ]} />

      {!status.hasSource ? (
        <Panel>
          <EmptyState
            title={t('sources.emptyTitle')}
            description={t(status.canManage ? 'sources.emptyManagerHint' : 'sources.emptyMemberHint')}
            action={status.canManage && (
              <Button
                type="primary"
                icon={<CloudUploadOutlined />}
                loading={busy === 'upload'}
                disabled={busy !== null || isClosed}
                onClick={() => folderInput.current?.click()}
              >
                {t('sources.uploadFolder')}
              </Button>
            )}
          />
        </Panel>
      ) : (
        <>
          <Panel
            title={t('sources.title')}
            description={t('sources.meta', {
              count: status.fileCount,
              size: formatBytes(status.totalBytes, language),
              user: status.updatedByUsername ?? '—',
              date: status.updatedAt ? formatDate(status.updatedAt, language) : '—',
            })}
            extra={
              <span className="project-sources__actions">
                {status.canManage && (
                  <Button
                    icon={<CloudUploadOutlined />}
                    loading={busy === 'upload'}
                    disabled={busy !== null || isClosed}
                    onClick={() => folderInput.current?.click()}
                  >
                    {t('sources.updateFolder')}
                  </Button>
                )}
                <Button
                  icon={<SyncOutlined />}
                  loading={busy === 'sync'}
                  disabled={busy !== null}
                  onClick={() => run('sync', async () => {
                    const result = await syncSources(projectId)
                    if (mounted.current) setStatus(result)
                  }, 'sources.synced')}
                >
                  {t('sources.sync')}
                </Button>
                <Button
                  type="primary"
                  icon={<CloudDownloadOutlined />}
                  loading={busy === 'download'}
                  disabled={busy !== null || !status.syncedCommit}
                  title={!status.syncedCommit ? t('sources.syncFirst') : undefined}
                  onClick={() => run('download', () => downloadSources(projectId), 'sources.downloaded')}
                >
                  {t('sources.download')}
                </Button>
              </span>
            }
          >
            <div className="project-sources__state">
              <span>{t('sources.head')}: <code>{status.headCommit?.slice(0, 7)}</code></span>
              {status.syncedCommit ? (
                status.isUpToDate
                  ? <Tag icon={<CheckCircleOutlined />} color="success">{t('sources.upToDate')}</Tag>
                  : <Tag color="warning">{t('sources.outdated', { commit: status.syncedCommit.slice(0, 7) })}</Tag>
              ) : (
                <Tag>{t('sources.notSynced')}</Tag>
              )}
              {status.syncedAt && (
                <span className="project-sources__muted">{t('sources.syncedAt', { date: formatDate(status.syncedAt, language) })}</span>
              )}
            </div>
            {!status.syncedCommit && <Alert type="info" showIcon title={t('sources.syncFirst')} />}
          </Panel>

          <Panel
            flush
            title={t('sources.files')}
            extra={
              <Input.Search
                allowClear
                size="small"
                className="project-sources__search"
                placeholder={t('sources.searchFiles')}
                value={search}
                onChange={event => setSearch(event.target.value)}
              />
            }
          >
            {query ? (
              // Arama bütün klasörlerde yapılır; sonuçlar tam yoluyla listelenir, tıklanınca klasörüne gidilir.
              matches.length === 0 ? (
                <EmptyState compact title={t('sources.noFiles')} />
              ) : (
                <ul className="project-sources__files">
                  {matches.map(file => {
                    const parent = file.path.includes('/') ? file.path.slice(0, file.path.lastIndexOf('/')) : ''
                    return (
                      <li key={file.path}>
                        <button
                          type="button"
                          className="project-sources__entry"
                          title={t('sources.openFolder')}
                          onClick={() => { setDir(parent); setSearch('') }}
                        >
                          <FileOutlined aria-hidden="true" />
                          <span className="project-sources__path">{file.path}</span>
                          <span className="project-sources__muted">{formatBytes(file.size, language)}</span>
                        </button>
                      </li>
                    )
                  })}
                </ul>
              )
            ) : (
              <FolderList
                files={status.files}
                dir={dir}
                crumbs={crumbs}
                language={language}
                onOpen={setDir}
              />
            )}
          </Panel>
        </>
      )}
    </div>
  )
}

type FolderListProps = {
  files: SourceFile[]
  dir: string
  crumbs: string[]
  language: string
  onOpen: (dir: string) => void
}

/** Kaynak gezgini: üstte konum şeridi, altında klasörün içeriği; klasöre tıklayınca içine girilir. */
function FolderList({ files, dir, crumbs, language, onOpen }: FolderListProps) {
  const { t } = useTranslation()
  const entries = useMemo(() => listFolder(files, dir, language), [files, dir, language])
  const parent = crumbs.slice(0, -1).join('/')

  return (
    <div className="project-sources__browser">
      <nav className="project-sources__crumbs" aria-label={t('sources.location')}>
        <button type="button" className="project-sources__crumb" disabled={!dir} onClick={() => onOpen('')}>
          <HomeOutlined aria-hidden="true" /> {t('sources.root')}
        </button>
        {crumbs.map((name, index) => {
          const path = crumbs.slice(0, index + 1).join('/')
          const last = index === crumbs.length - 1
          return (
            <span key={path} className="project-sources__crumb-item">
              <RightOutlined aria-hidden="true" className="project-sources__crumb-sep" />
              <button
                type="button"
                className="project-sources__crumb"
                disabled={last}
                aria-current={last ? 'location' : undefined}
                onClick={() => onOpen(path)}
              >
                {name}
              </button>
            </span>
          )
        })}
      </nav>

      <ul className="project-sources__files">
        {dir && (
          <li>
            <button type="button" className="project-sources__entry" onClick={() => onOpen(parent)}>
              <RollbackOutlined aria-hidden="true" />
              <span className="project-sources__path project-sources__muted">{t('sources.up')}</span>
            </button>
          </li>
        )}
        {entries.length === 0 && (
          <li><EmptyState compact title={t('sources.noFiles')} /></li>
        )}
        {entries.map(entry => (
          <li key={entry.path}>
            {entry.kind === 'folder' ? (
              <button type="button" className="project-sources__entry project-sources__entry--folder" onClick={() => onOpen(entry.path)}>
                <FolderOutlined aria-hidden="true" className="project-sources__folder-icon" />
                <span className="project-sources__path">{entry.name}</span>
                <span className="project-sources__muted">
                  {t('sources.folderMeta', { count: entry.count, size: formatBytes(entry.size, language) })}
                </span>
                <RightOutlined aria-hidden="true" className="project-sources__muted" />
              </button>
            ) : (
              <div className="project-sources__entry project-sources__entry--file">
                <FileOutlined aria-hidden="true" />
                <span className="project-sources__path">{entry.name}</span>
                <span className="project-sources__muted">{formatBytes(entry.size, language)}</span>
              </div>
            )}
          </li>
        ))}
      </ul>
    </div>
  )
}
