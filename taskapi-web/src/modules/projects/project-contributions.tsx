import { useEffect, useMemo, useRef, useState } from 'react'
import {
  BranchesOutlined, CodeOutlined, ExclamationCircleOutlined, GithubOutlined, TeamOutlined, TrophyOutlined,
} from '@ant-design/icons'
import { Alert, Segmented, Select, Skeleton, Table, Tag, Tooltip } from 'antd'
import type { TableColumnsType } from 'antd'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { EmptyState, NoticeStack, Panel, StatBar, UserLabel } from '../../components'
import type { SourceContributor, SourceLastActivity, SourceStats } from '../../types/source'
import { formatDate, formatRelative } from '../../utils/date'
import { getErrorKey } from '../../utils/errors'
import { getSourceStats, mapSourceAuthor } from '../../utils/sources'
import { taskCode } from '../../utils/tasks'

type ProjectContributionsProps = {
  projectId: number
  reloadKey: number
  onOpenTask: (taskId: number) => void
}

const periods = [7, 30, 90, 0] as const
// Açık ve koyu temada okunur, birbirinden ayrışan renkler; tanınmayan yazarlar gri.
const palette = ['#6366F1', '#10B981', '#F59E0B', '#EF4444', '#06B6D4', '#A855F7', '#84CC16', '#EC4899']
const otherColor = '#94A3B8'
const otherKey = '__other'

/**
 * Üyeler sekmesi → Kod katkıları. GitHub commit'leri kişilere göre:
 * yönetici herkesi, sıralamayı, klasör haritasını ve tanınmayan yazarları görür; üye kendi satırını ve genel grafiği.
 */
export default function ProjectContributions({ projectId, reloadKey, onOpenTask }: ProjectContributionsProps) {
  const { t, i18n } = useTranslation()
  const language = i18n.resolvedLanguage ?? 'tr'
  const [days, setDays] = useState<number>(30)
  const [result, setResult] = useState<{ key: string; stats?: SourceStats; errorKey?: string } | null>(null)
  const [mapping, setMapping] = useState<string | null>(null)
  const [mapErrorKey, setMapErrorKey] = useState<string | null>(null)
  const [mapVersion, setMapVersion] = useState(0)
  const mounted = useRef(true)
  const requestKey = `${projectId}:${days}:${reloadKey}:${mapVersion}`

  useEffect(() => {
    mounted.current = true
    const controller = new AbortController()

    getSourceStats(projectId, days, controller.signal)
      .then(stats => setResult({ key: requestKey, stats }))
      .catch(error => { if (!controller.signal.aborted) setResult({ key: requestKey, errorKey: getErrorKey(error) }) })

    return () => {
      mounted.current = false
      controller.abort()
    }
  }, [projectId, days, requestKey])

  // Yeni dönem yüklenirken eski veri gösterilir (sayfa zıplamaz).
  const stats = result?.stats ?? null
  const loading = result?.key !== requestKey

  // Grafikte renkler: en çok commit atan katkıcılar sırayla, kalanlar "Diğer".
  const colors = useMemo(() => {
    const map = new Map<string, string>()
    stats?.contributors.filter(item => item.commits > 0).slice(0, palette.length).forEach((item, index) => map.set(item.key, palette[index]))
    return map
  }, [stats])

  async function mapAuthor(authorKey: string, userId: number | null) {
    if (mapping) return
    setMapping(authorKey)
    setMapErrorKey(null)
    try {
      await mapSourceAuthor(projectId, authorKey, userId)
      if (mounted.current) setMapVersion(current => current + 1)
    } catch (error) {
      if (mounted.current) setMapErrorKey(getErrorKey(error))
    } finally {
      if (mounted.current) setMapping(null)
    }
  }

  const periodSelect = (
    <Segmented
      size="small"
      value={days}
      disabled={loading}
      options={periods.map(value => ({ value, label: value === 0 ? t('contributions.all') : t('contributions.days', { count: value }) }))}
      onChange={value => setDays(Number(value))}
    />
  )

  if (!stats) {
    return result?.errorKey
      ? <NoticeStack notices={[{ type: 'error', title: t(result.errorKey) }]} />
      : <Panel title={t('contributions.title')}><Skeleton active paragraph={{ rows: 4 }} /></Panel>
  }

  if (!stats.isConnected) {
    return (
      <Panel title={t('contributions.title')}>
        <EmptyState compact icon={<GithubOutlined />} title={t('contributions.notConnected')} description={t('contributions.notConnectedHint')} />
      </Panel>
    )
  }

  const me = stats.contributors.find(item => item.isMe)
  const nameOf = (key: string) =>
    stats.contributors.find(item => item.key === key)?.displayName
    ?? stats.unmatchedAuthors.find(item => item.key === key)?.login
    ?? stats.unmatchedAuthors.find(item => item.key === key)?.name
    ?? key

  return (
    <div className="project-contributions">
      <Panel
        title={t('contributions.title')}
        description={t(stats.canManage ? 'contributions.descriptionManager' : 'contributions.descriptionMember')}
        extra={periodSelect}
      >
        {me && !me.gitHubLogin && (
          <Alert
            type="info"
            showIcon
            className="project-contributions__alert"
            title={t('contributions.noLoginTitle')}
            description={<>{t('contributions.noLoginHint')} <Link to="/profile">{t('contributions.goProfile')}</Link></>}
          />
        )}

        <StatBar items={[
          { key: 'commits', icon: <BranchesOutlined />, label: t('contributions.commits'), value: stats.totalCommits },
          {
            key: 'lines',
            icon: <CodeOutlined />,
            label: t('contributions.lines'),
            value: <span><span className="project-contributions__add">+{stats.totalAdditions}</span> <span className="project-contributions__del">−{stats.totalDeletions}</span></span>,
          },
          { key: 'people', icon: <TeamOutlined />, label: t('contributions.activePeople'), value: stats.activeContributors },
        ]} />

        <ActivityChart stats={stats} colors={colors} nameOf={nameOf} language={language} />
      </Panel>

      {stats.canManage ? (
        <Panel title={t('contributions.people')} flush>
          <ContributorTable stats={stats} language={language} onOpenTask={onOpenTask} />
        </Panel>
      ) : me && (
        <Panel title={t('contributions.mine')}>
          <ContributorCard contributor={me} language={language} onOpenTask={onOpenTask} />
        </Panel>
      )}

      {stats.canManage && stats.folders.length > 0 && (
        <Panel title={t('contributions.folders')} description={t('contributions.foldersHint')} flush>
          <FolderHeatmap stats={stats} nameOf={nameOf} />
        </Panel>
      )}

      {stats.canManage && stats.unmatchedAuthors.length > 0 && (
        <Panel title={t('contributions.unmatched')} description={t('contributions.unmatchedHint')} flush>
          <NoticeStack inset notices={[mapErrorKey && { type: 'error', title: t(mapErrorKey) }]} />
          <ul className="project-contributions__authors">
            {stats.unmatchedAuthors.map(author => (
              <li key={author.key} className="project-contributions__author">
                <div className="project-contributions__author-text">
                  <strong>{author.login ? '@' + author.login : author.name}</strong>
                  <span className="project-contributions__muted">
                    {[author.login ? author.name : null, author.email].filter(Boolean).join(' · ')}
                  </span>
                  <span className="project-contributions__muted">
                    {t('contributions.authorMeta', { count: author.commits, time: formatRelative(author.lastAt, language) })}
                  </span>
                </div>
                <Select<number>
                  className="project-contributions__author-select"
                  placeholder={t('contributions.linkTo')}
                  loading={mapping === author.key}
                  disabled={mapping !== null}
                  options={stats.members.map(member => ({ value: member.userId, label: <UserLabel name={member.username} /> }))}
                  onChange={userId => { void mapAuthor(author.key, userId) }}
                />
              </li>
            ))}
          </ul>
        </Panel>
      )}
    </div>
  )
}

type ChartProps = {
  stats: SourceStats
  colors: Map<string, string>
  nameOf: (key: string) => string
  language: string
}

/** Günlük (ya da haftalık) commit çubukları; yöneticide kişilere göre renkli, üyede tek renk. */
function ActivityChart({ stats, colors, nameOf, language }: ChartProps) {
  const { t } = useTranslation()
  const max = Math.max(1, ...stats.activity.map(bucket => bucket.total))
  const labelEvery = Math.max(1, Math.ceil(stats.activity.length / 8))

  if (stats.totalCommits === 0) {
    return <EmptyState compact title={t('contributions.noCommits')} />
  }

  const legend = stats.canManage
    ? [...colors.entries()].map(([key, color]) => ({ key, color, name: nameOf(key) }))
    : []
  const hasOthers = stats.canManage && stats.activity.some(bucket => Object.keys(bucket.counts).some(key => !colors.has(key)))

  return (
    <figure className="contribution-chart">
      <div className="contribution-chart__bars" role="img" aria-label={t('contributions.chartLabel')}>
        {stats.activity.map((bucket, index) => {
          const segments = stats.canManage
            ? Object.entries(bucket.counts).reduce<Record<string, number>>((all, [key, count]) => {
              const target = colors.has(key) ? key : otherKey
              all[target] = (all[target] ?? 0) + count
              return all
            }, {})
            : { total: bucket.total }

          const label = stats.bucket === 'week'
            ? t('contributions.weekOf', { date: formatLocalDay(bucket.start, language, true) })
            : formatLocalDay(bucket.start, language, true)

          return (
            <Tooltip
              key={bucket.start}
              title={
                <div>
                  <strong>{label}</strong> · {t('contributions.commitCount', { count: bucket.total })}
                  {stats.canManage && Object.entries(bucket.counts).map(([key, count]) => (
                    <div key={key}>{nameOf(key)}: {count}</div>
                  ))}
                </div>
              }
            >
              <div className="contribution-chart__column">
                <div className="contribution-chart__stack" style={{ height: `${(bucket.total / max) * 100}%` }}>
                  {Object.entries(segments).map(([key, count]) => (
                    <span
                      key={key}
                      className="contribution-chart__segment"
                      style={{
                        flexGrow: count,
                        background: stats.canManage ? (colors.get(key) ?? otherColor) : 'var(--app-primary)',
                      }}
                    />
                  ))}
                </div>
                <span className="contribution-chart__label">
                  {index % labelEvery === 0 ? formatLocalDay(bucket.start, language, false) : ''}
                </span>
              </div>
            </Tooltip>
          )
        })}
      </div>
      {legend.length > 0 && (
        <figcaption className="contribution-chart__legend">
          {legend.map(item => (
            <span key={item.key}><i style={{ background: item.color }} />{item.name}</span>
          ))}
          {hasOthers && <span><i style={{ background: otherColor }} />{t('contributions.others')}</span>}
        </figcaption>
      )}
    </figure>
  )
}

// Sunucu günü "yyyy-MM-dd" olarak verir; saat dilimi kaymasın diye yerel tarih olarak kurulur.
function formatLocalDay(value: string, language: string, withYear: boolean) {
  const [year, month, day] = value.split('-').map(Number)
  return new Intl.DateTimeFormat(language === 'en' ? 'en-US' : 'tr-TR', withYear
    ? { day: '2-digit', month: '2-digit', year: 'numeric' }
    : { day: 'numeric', month: 'short' }).format(new Date(year, month - 1, day))
}

type ContributorProps = {
  language: string
  onOpenTask: (taskId: number) => void
}

/** Son push: ne zaman, hangi commit, hangi görev(ler) için. */
function LastActivity({ last, language, onOpenTask }: ContributorProps & { last: SourceLastActivity | null }) {
  const { t } = useTranslation()
  if (!last) return <span className="project-contributions__muted">{t('contributions.never')}</span>

  return (
    <div className="project-contributions__last">
      <Tooltip title={`${formatDate(last.at, language)} · ${t(last.isPush ? 'contributions.realPush' : 'contributions.commitTime')}`}>
        <span className="project-contributions__when">{formatRelative(last.at, language)}</span>
      </Tooltip>
      <a className="project-contributions__message" href={last.url} target="_blank" rel="noreferrer" title={last.message}>
        {last.message || last.sha.slice(0, 7)}
      </a>
      {last.tasks.length > 0 ? (
        <span className="project-contributions__tasks">
          {last.tasks.map(task => (
            task.taskId ? (
              <Tooltip key={task.number} title={task.title}>
                <Tag className="project-contributions__task" color="processing" onClick={() => onOpenTask(task.taskId!)}>{taskCode(task.number)}</Tag>
              </Tooltip>
            ) : (
              <Tooltip key={task.number} title={t('contributions.taskMissing')}>
                <Tag>{taskCode(task.number)}</Tag>
              </Tooltip>
            )
          ))}
        </span>
      ) : (
        <span className="project-contributions__muted">{t('contributions.noTask')}</span>
      )}
    </div>
  )
}

function Folders({ contributor }: { contributor: SourceContributor }) {
  if (contributor.topFolders.length === 0) return <span className="project-contributions__muted">—</span>

  return (
    <ul className="project-contributions__folders">
      {contributor.topFolders.map(folder => (
        <li key={folder.path}>
          <span className="project-contributions__folder-path" title={folder.path}>{folder.path}</span>
          <span className="project-contributions__folder-bar"><i style={{ width: `${folder.share}%` }} /></span>
          <span className="project-contributions__muted">%{folder.share}</span>
        </li>
      ))}
    </ul>
  )
}

function ContributorTable({ stats, language, onOpenTask }: ContributorProps & { stats: SourceStats }) {
  const { t } = useTranslation()

  const columns: TableColumnsType<SourceContributor> = [
    {
      key: 'rank',
      title: <TrophyOutlined aria-label={t('contributions.rank')} />,
      width: 48,
      align: 'center',
      render: (_, item) => item.rank > 0 ? <span className={'project-contributions__rank project-contributions__rank--' + item.rank}>{item.rank}</span> : '—',
    },
    {
      key: 'member',
      title: t('contributions.member'),
      render: (_, item) => (
        <div className="project-contributions__person">
          <UserLabel name={item.displayName} />
          {item.gitHubLogin ? (
            <span className="project-contributions__muted">@{item.gitHubLogin}</span>
          ) : (
            <Tooltip title={t('contributions.noLoginShort')}>
              <Tag icon={<ExclamationCircleOutlined />} color="warning">{t('contributions.noLogin')}</Tag>
            </Tooltip>
          )}
          {!item.isMember && <Tag>{t('contributions.formerMember')}</Tag>}
        </div>
      ),
    },
    {
      key: 'last',
      title: t('contributions.lastPush'),
      render: (_, item) => <LastActivity last={item.last} language={language} onOpenTask={onOpenTask} />,
    },
    { key: 'commits', title: t('contributions.commits'), dataIndex: 'commits', align: 'right', width: 90 },
    {
      key: 'lines',
      title: t('contributions.lines'),
      align: 'right',
      width: 120,
      render: (_, item) => (
        <span className="project-contributions__nowrap">
          <span className="project-contributions__add">+{item.additions}</span> <span className="project-contributions__del">−{item.deletions}</span>
        </span>
      ),
    },
    { key: 'days', title: t('contributions.activeDays'), dataIndex: 'activeDays', align: 'right', width: 100 },
    {
      key: 'tasks',
      title: t('contributions.tasks'),
      width: 120,
      render: (_, item) => (
        <span className="project-contributions__nowrap">
          {item.linkedTasks}
          {item.unlinkedCommits > 0 && (
            <Tooltip title={t('contributions.unlinkedHint', { count: item.unlinkedCommits })}>
              <Tag className="project-contributions__unlinked" color="warning">{t('contributions.unlinked', { count: item.unlinkedCommits })}</Tag>
            </Tooltip>
          )}
        </span>
      ),
    },
    { key: 'folders', title: t('contributions.where'), width: 260, render: (_, item) => <Folders contributor={item} /> },
  ]

  return (
    <Table<SourceContributor>
      rowKey="key"
      size="middle"
      columns={columns}
      dataSource={stats.contributors}
      pagination={false}
      scroll={{ x: 1000 }}
      rowClassName={item => item.isMe ? 'project-contributions__row--me' : ''}
    />
  )
}

/** Üyenin kendi özeti. */
function ContributorCard({ contributor, language, onOpenTask }: ContributorProps & { contributor: SourceContributor }) {
  const { t } = useTranslation()

  return (
    <dl className="project-contributions__card">
      <dt>{t('contributions.lastPush')}</dt>
      <dd><LastActivity last={contributor.last} language={language} onOpenTask={onOpenTask} /></dd>
      <dt>{t('contributions.commits')}</dt>
      <dd>{contributor.commits}</dd>
      <dt>{t('contributions.lines')}</dt>
      <dd><span className="project-contributions__add">+{contributor.additions}</span> <span className="project-contributions__del">−{contributor.deletions}</span></dd>
      <dt>{t('contributions.activeDays')}</dt>
      <dd>{contributor.activeDays}</dd>
      <dt>{t('contributions.tasks')}</dt>
      <dd>
        {contributor.linkedTasks}
        {contributor.unlinkedCommits > 0 && (
          <span className="project-contributions__muted"> · {t('contributions.unlinkedHint', { count: contributor.unlinkedCommits })}</span>
        )}
      </dd>
      <dt>{t('contributions.where')}</dt>
      <dd><Folders contributor={contributor} /></dd>
    </dl>
  )
}

/** Klasör × kişi: hücre koyuluğu o kişinin o klasördeki değişiklik payı. */
function FolderHeatmap({ stats, nameOf }: { stats: SourceStats; nameOf: (key: string) => string }) {
  const { t } = useTranslation()
  const people = [...new Set(stats.folders.flatMap(folder => Object.keys(folder.byContributor)))]
    .map(key => ({ key, total: stats.folders.reduce((sum, folder) => sum + (folder.byContributor[key] ?? 0), 0) }))
    .sort((a, b) => b.total - a.total)
    .slice(0, 6)
  const max = Math.max(1, ...stats.folders.flatMap(folder => people.map(person => folder.byContributor[person.key] ?? 0)))

  return (
    <div className="folder-heatmap">
      <table>
        <thead>
          <tr>
            <th>{t('contributions.folder')}</th>
            {people.map(person => <th key={person.key} title={nameOf(person.key)}>{nameOf(person.key)}</th>)}
          </tr>
        </thead>
        <tbody>
          {stats.folders.map(folder => (
            <tr key={folder.path}>
              <th scope="row" title={folder.path}>{folder.path}</th>
              {people.map(person => {
                const value = folder.byContributor[person.key] ?? 0
                return (
                  <td key={person.key}>
                    <span
                      className="folder-heatmap__cell"
                      style={{ opacity: value === 0 ? 0.08 : 0.25 + (value / max) * 0.75 }}
                      title={t('contributions.changes', { count: value })}
                    />
                    <span className="folder-heatmap__value">{value || ''}</span>
                  </td>
                )
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
