import { useEffect, useMemo, useRef, useState } from 'react'
import {
  CheckCircleOutlined, CloudDownloadOutlined, DisconnectOutlined, EditOutlined, ExclamationCircleOutlined, FileOutlined,
  FolderOutlined, GithubOutlined, HomeOutlined, MoreOutlined, RightOutlined, RollbackOutlined, SyncOutlined,
} from '@ant-design/icons'
import { Alert, App, Button, Collapse, Dropdown, Input, Skeleton, Tag, Tooltip, Typography } from 'antd'
import { useTranslation } from 'react-i18next'
import { EmptyState, NoticeStack, Panel } from '../../components'
import type { SourceEntry, SourceStatus } from '../../types/source'
import { formatDate, formatRelative } from '../../utils/date'
import { getErrorKey } from '../../utils/errors'
import { formatBytes } from '../../utils/files'
import { acknowledgeSource, disconnectSource, downloadSources, getSourceStatus, refreshSource, webhookUrl } from '../../utils/sources'
import SourceCommands from './source-commands'
import SourceCommitList from './source-commit-list'
import SourceConnect from './source-connect'
import SourceFileView from './source-file'

type ProjectSourcesProps = {
  projectId: number
  isClosed: boolean
  reloadKey: number
  /** Kullanıcı güncellemeyi aldığını işaretledi; proje uyarısı da kapanır. */
  onAcknowledged: () => void
}

type FolderEntry = { kind: 'folder'; name: string; path: string; count: number; size: number }
type FileEntry = { kind: 'file'; name: string; path: string; size: number }
type BusyKind = 'refresh' | 'download' | 'acknowledge' | 'disconnect'

/** Düz dosya listesinden bir klasörün doğrudan içeriği: önce klasörler, sonra dosyalar (ada göre). */
function listFolder(files: SourceEntry[], dir: string, language: string) {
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

/**
 * Proje sayfası → Kaynaklar. Kaynağın tek doğrusu GitHub'dır: yönetici depoyu bağlar,
 * herkes dosyaları gezer, son commit'leri görür ve güncellemeyi aldığını işaretler.
 */
export default function ProjectSources({ projectId, isClosed, reloadKey, onAcknowledged }: ProjectSourcesProps) {
  const { t, i18n } = useTranslation()
  const { modal } = App.useApp()
  const language = i18n.resolvedLanguage ?? 'tr'
  const [status, setStatus] = useState<SourceStatus | null>(null)
  const [busy, setBusy] = useState<BusyKind | null>(null)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [successKey, setSuccessKey] = useState<string | null>(null)
  const [search, setSearch] = useState('')
  const [dir, setDir] = useState('')
  const [connectOpen, setConnectOpen] = useState(false)
  const [viewing, setViewing] = useState<string | null>(null)
  const mounted = useRef(true)

  useEffect(() => {
    mounted.current = true
    const controller = new AbortController()

    getSourceStatus(projectId, controller.signal)
      .then(result => {
        setStatus(result)
        setErrorKey(null)
        // Bulunulan klasör yeni sürümde de varsa orada kalınır.
        setDir(current => current && result.files.some(file => file.path.startsWith(current + '/')) ? current : '')
      })
      .catch(error => { if (!controller.signal.aborted) setErrorKey(getErrorKey(error)) })

    return () => {
      mounted.current = false
      controller.abort()
    }
  }, [projectId, reloadKey])

  async function run(kind: BusyKind, action: () => Promise<void>, doneKey: string | null) {
    if (busy) return
    setBusy(kind)
    setErrorKey(null)
    setSuccessKey(null)
    try {
      await action()
      if (mounted.current && doneKey) setSuccessKey(doneKey)
    } catch (error) {
      if (mounted.current) setErrorKey(getErrorKey(error))
    } finally {
      if (mounted.current) setBusy(null)
    }
  }

  function confirmDisconnect() {
    modal.confirm({
      title: t('sources.disconnectTitle'),
      content: t('sources.disconnectBody'),
      okText: t('sources.disconnect'),
      okButtonProps: { danger: true },
      cancelText: t('taskUi.cancel'),
      onOk: () => run('disconnect', async () => {
        await disconnectSource(projectId)
        if (mounted.current) setStatus(current => current && { ...current, isConnected: false, repository: null, head: null, files: [], recentCommits: [] })
      }, 'sources.disconnected'),
    })
  }

  if (!status) {
    return errorKey
      ? <NoticeStack notices={[{ type: 'error', title: t(errorKey) }]} />
      : <Panel><Skeleton active paragraph={{ rows: 5 }} /></Panel>
  }

  const connectDialog = (
    <SourceConnect
      open={connectOpen}
      projectId={projectId}
      current={status.repository}
      onCancel={() => setConnectOpen(false)}
      onConnected={result => {
        setConnectOpen(false)
        setStatus(result)
        setDir('')
        setSuccessKey('sources.connected')
        onAcknowledged()
      }}
    />
  )

  const notices = (
    <NoticeStack notices={[
      errorKey && { type: 'error', title: t(errorKey) },
      successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
    ]} />
  )

  if (!status.isConnected || !status.repository) {
    return (
      <div className="project-sources">
        {notices}
        <Panel>
          <EmptyState
            icon={<GithubOutlined />}
            title={t('sources.emptyTitle')}
            description={t(status.canManage ? 'sources.emptyManagerHint' : 'sources.emptyMemberHint')}
            action={status.canManage && (
              <Button type="primary" icon={<GithubOutlined />} disabled={isClosed} onClick={() => setConnectOpen(true)}>
                {t('sources.connectGitHub')}
              </Button>
            )}
          />
        </Panel>
        {connectDialog}
      </div>
    )
  }

  const repository = status.repository
  const head = status.head
  const query = search.trim().toLocaleLowerCase(language)
  const matches = query ? status.files.filter(file => file.path.toLocaleLowerCase(language).includes(query)) : []
  const crumbs = dir ? dir.split('/') : []
  const errorText = status.lastError && t(`errors.${errorKeyFor(status.lastError)}`)

  return (
    <div className="project-sources">
      {notices}

      <Panel
        title={
          <a className="project-sources__repo" href={repository.url} target="_blank" rel="noreferrer">
            <GithubOutlined aria-hidden="true" /> {repository.owner}/{repository.name}
          </a>
        }
        description={t('sources.repoMeta', {
          user: repository.connectedByUsername ?? '—',
          date: formatDate(repository.connectedAt, language),
        })}
        extra={
          <span className="project-sources__actions">
            <Tooltip title={status.lastCheckedAt ? t('sources.lastChecked', { time: formatRelative(status.lastCheckedAt, language) }) : undefined}>
              <Button
                icon={<SyncOutlined />}
                loading={busy === 'refresh'}
                disabled={busy !== null}
                onClick={() => run('refresh', async () => {
                  const result = await refreshSource(projectId)
                  if (mounted.current) setStatus(result)
                }, 'sources.refreshed')}
              >
                {t('sources.refresh')}
              </Button>
            </Tooltip>
            <Button
              icon={<CloudDownloadOutlined />}
              loading={busy === 'download'}
              disabled={busy !== null || !head}
              onClick={() => run('download', () => downloadSources(projectId), null)}
            >
              {t('sources.download')}
            </Button>
            {status.canManage && (
              <Dropdown
                trigger={['click']}
                menu={{
                  items: [
                    { key: 'edit', icon: <EditOutlined />, label: t('sources.editConnection'), disabled: isClosed },
                    { key: 'disconnect', icon: <DisconnectOutlined />, label: t('sources.disconnect'), danger: true },
                  ],
                  onClick: ({ key }) => key === 'edit' ? setConnectOpen(true) : confirmDisconnect(),
                }}
              >
                <Button icon={<MoreOutlined />} aria-label={t('sources.manage')} disabled={busy !== null} />
              </Dropdown>
            )}
          </span>
        }
      >
        {errorText && (
          <Alert
            type="warning"
            showIcon
            icon={<ExclamationCircleOutlined />}
            title={t('sources.syncProblem')}
            description={status.canManage ? `${errorText} ${t('sources.syncProblemManager')}` : errorText}
            action={status.canManage && !isClosed && (
              <Button size="small" onClick={() => setConnectOpen(true)}>{t('sources.editConnection')}</Button>
            )}
          />
        )}

        <div className="project-sources__head">
          <Tag icon={<GithubOutlined />} className="project-sources__branch">{repository.branch}</Tag>
          {head ? (
            <>
              <a href={head.url} target="_blank" rel="noreferrer"><code>{head.sha.slice(0, 7)}</code></a>
              <span className="project-sources__head-message" title={head.message}>{head.message}</span>
              <span className="project-sources__muted">
                {head.authorLogin ?? head.authorName} · {formatRelative(head.committedAt, language)}
              </span>
            </>
          ) : (
            <span className="project-sources__muted">{t('sources.notReadYet')}</span>
          )}
        </div>

        {head && (
          <div className="project-sources__state">
            {status.isUpToDate ? (
              <Tag icon={<CheckCircleOutlined />} color="success">{t('sources.upToDate')}</Tag>
            ) : (
              <>
                <Tag color="warning">{t(status.seenCommit ? 'sources.outdated' : 'sources.neverTaken')}</Tag>
                <Button
                  size="small"
                  type="primary"
                  loading={busy === 'acknowledge'}
                  disabled={busy !== null}
                  onClick={() => run('acknowledge', async () => {
                    await acknowledgeSource(projectId)
                    if (mounted.current) setStatus(current => current && { ...current, isUpToDate: true, seenCommit: head.sha })
                    onAcknowledged()
                  }, 'sources.acknowledged')}
                >
                  {t('sources.acknowledge')}
                </Button>
              </>
            )}
            {status.seenAt && (
              <span className="project-sources__muted">{t('sources.seenAt', { time: formatRelative(status.seenAt, language) })}</span>
            )}
          </div>
        )}

        <SourceCommands cloneUrl={repository.cloneUrl} branch={repository.branch} />

        {status.canManage && repository.webhookSecret && (
          <Collapse
            size="small"
            className="project-sources__webhook"
            items={[{
              key: 'webhook',
              label: t('sources.webhookTitle'),
              children: (
                <>
                  <p className="project-sources__muted">{t('sources.webhookIntro')}</p>
                  <ol className="project-sources__steps">
                    <li>{t('sources.webhookStep1', { repo: `${repository.owner}/${repository.name}` })}</li>
                    <li>{t('sources.webhookStep2')} <Typography.Text code copyable>{webhookUrl(projectId)}</Typography.Text></li>
                    <li>{t('sources.webhookStep3')}</li>
                    <li>{t('sources.webhookStep4')} <Typography.Text code copyable={{ text: repository.webhookSecret }}>••••••••</Typography.Text></li>
                    <li>{t('sources.webhookStep5')}</li>
                  </ol>
                </>
              ),
            }]}
          />
        )}
      </Panel>

      <Panel
        flush
        title={t('sources.files')}
        description={status.filesTruncated ? t('sources.filesTruncated') : undefined}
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
          // Arama bütün klasörlerde yapılır; sonuçlar tam yoluyla listelenir, tıklanınca dosya açılır.
          matches.length === 0 ? (
            <EmptyState compact title={t('sources.noFiles')} />
          ) : (
            <ul className="project-sources__files">
              {matches.slice(0, 200).map(file => (
                <li key={file.path}>
                  <button type="button" className="project-sources__entry" onClick={() => setViewing(file.path)}>
                    <FileOutlined aria-hidden="true" />
                    <span className="project-sources__path">{file.path}</span>
                    <span className="project-sources__muted">{formatBytes(file.size, language)}</span>
                  </button>
                </li>
              ))}
            </ul>
          )
        ) : (
          <FolderList
            files={status.files}
            dir={dir}
            crumbs={crumbs}
            language={language}
            onOpen={setDir}
            onOpenFile={setViewing}
          />
        )}
      </Panel>

      {status.recentCommits.length > 0 && (
        <Panel title={t('sources.recentCommits')} flush>
          <SourceCommitList commits={status.recentCommits} />
        </Panel>
      )}

      {connectDialog}
      <SourceFileView projectId={projectId} path={viewing} onClose={() => setViewing(null)} />
    </div>
  )
}

// Sunucunun hata kodu → çeviri anahtarı (errors.ts ile aynı adlar).
function errorKeyFor(code: string) {
  const known: Record<string, string> = {
    GITHUB_TOKEN_REJECTED: 'githubTokenRejected',
    GITHUB_REPOSITORY_NOT_FOUND: 'githubRepositoryNotFound',
    GITHUB_BRANCH_NOT_FOUND: 'githubBranchNotFound',
    GITHUB_RATE_LIMITED: 'githubRateLimited',
  }
  return known[code] ?? 'githubUnavailable'
}

type FolderListProps = {
  files: SourceEntry[]
  dir: string
  crumbs: string[]
  language: string
  onOpen: (dir: string) => void
  onOpenFile: (path: string) => void
}

/** Kaynak gezgini: üstte konum şeridi, altında klasörün içeriği; klasöre tıklayınca içine, dosyaya tıklayınca içeriğine. */
function FolderList({ files, dir, crumbs, language, onOpen, onOpenFile }: FolderListProps) {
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
              <button type="button" className="project-sources__entry project-sources__entry--file" onClick={() => onOpenFile(entry.path)}>
                <FileOutlined aria-hidden="true" />
                <span className="project-sources__path">{entry.name}</span>
                <span className="project-sources__muted">{formatBytes(entry.size, language)}</span>
              </button>
            )}
          </li>
        ))}
      </ul>
    </div>
  )
}
