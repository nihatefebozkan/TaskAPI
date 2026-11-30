import { useEffect, useRef, useState } from 'react'
import {
  AppstoreOutlined, CalendarOutlined, FolderOpenOutlined, PlusOutlined, ReloadOutlined, SearchOutlined, UnorderedListOutlined,
} from '@ant-design/icons'
import { Button, Checkbox, Input, Progress, Segmented, Select, Skeleton, Spin, Table, Tag, Tooltip } from 'antd'
import type { TableColumnsType } from 'antd'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { usePermissions } from '../../context/permissions-context'
import { useCurrentUser, useCurrentUsername } from '../../context/current-user'
import type { ProjectItem } from '../../types/project'
import { AppModules, PermissionLevels } from '../../types/role'
import { useSessionCheck } from '../../context/use-session-check'
import { pickQuery, useQueryState } from '../../context/use-query-state'
import { focusPageSearch, useHotkeys } from '../../context/use-hotkeys'
import { formatDate, formatDay, parseDate } from '../../utils/date'
import { getErrorKey } from '../../utils/errors'
import { getProjects } from '../../utils/projects'
import { EmptyState, NoticeStack, Page, UserLabel } from '../../components'
import ProjectEditor from './project-editor'
import './styles/index.css'

type Scope = 'active' | 'closed' | 'personal' | 'all'
type SortKey = 'endDate' | 'startDate' | 'name'

const scopeTests: Record<Scope, (project: ProjectItem) => boolean> = {
  active: project => !project.isClosed,
  closed: project => project.isClosed,
  personal: project => project.isPersonal,
  all: () => true,
}

// Kapalı projeler sonda; aynı grupta seçilen alana göre sıralanır.
function compareProjects(sort: SortKey, language: string) {
  return (a: ProjectItem, b: ProjectItem) => {
    if (a.isClosed !== b.isClosed) return a.isClosed ? 1 : -1
    if (sort === 'name') return (a.name ?? '').localeCompare(b.name ?? '', language)
    return parseDate(a[sort]).getTime() - parseDate(b[sort]).getTime()
  }
}

const scopes = ['active', 'closed', 'personal', 'all'] as const
const sortKeys = ['endDate', 'startDate', 'name'] as const
const views = ['mine', 'joined'] as const
type View = typeof views[number]

type Layout = 'cards' | 'list'
const layoutStorageKey = 'projectsLayout'

// Görünüm tercihi tarayıcıda saklanır (kart / liste).
function readLayout(): Layout {
  try {
    return localStorage.getItem(layoutStorageKey) === 'list' ? 'list' : 'cards'
  } catch {
    return 'cards'
  }
}

/** Süresi geçmiş ya da kapatılmış proje; kayıtlı olduğum projelerde soluk gösterilir. */
function isExpired(project: ProjectItem, now: number) {
  return project.isClosed || parseDate(project.endDate).getTime() < now
}

export default function ProjectsPage() {
  const { t, i18n } = useTranslation()
  const navigate = useNavigate()
  const sessionLost = useSessionCheck()
  const { can, permissions } = usePermissions()
  const [projects, setProjects] = useState<ProjectItem[]>([])
  const [loading, setLoading] = useState(true)
  const [reload, setReload] = useState(0)
  const [creating, setCreating] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [successKey, setSuccessKey] = useState<string | null>(null)
  const [now] = useState(() => Date.now())
  const mounted = useRef(false)
  const currentUsername = useCurrentUsername()
  // Sekme, arama ve sıralama adreste tutulur; yenileme ve Geri aynı görünümü açar.
  const [query, setQuery] = useQueryState()
  const scope = pickQuery(query.scope, scopes, 'active')
  const search = query.q ?? ''
  const sort = pickQuery(query.sort, sortKeys, 'endDate')
  const setScope = (value: Scope) => setQuery({ scope: value === 'active' ? undefined : value })
  const setSearch = (value: string) => setQuery({ q: value })
  const setSort = (value: SortKey) => setQuery({ sort: value === 'endDate' ? undefined : value })
  // Admin olmayan kullanıcı: kendi açtığı projeler ve üyesi olduğu projeler ayrı görünür.
  const view = pickQuery(query.view, views, 'mine')
  const showExpired = query.expired === '1'
  const setShowExpired = (value: boolean) => setQuery({ expired: value ? 1 : undefined })

  const language = i18n.resolvedLanguage ?? 'tr'
  const blocked = loading
  const canCreatePersonal = can(AppModules.Projects, PermissionLevels.View)
  const [layout, setLayoutState] = useState<Layout>(readLayout)

  function setLayout(value: Layout) {
    setLayoutState(value)
    try {
      localStorage.setItem(layoutStorageKey, value)
    } catch {
      // Depolama kapalıysa tercih yalnız bu oturumda geçerli.
    }
  }
  const isAdmin = permissions?.isAdmin === true
  const userId = useCurrentUser()?.id ?? null
  const hasNoAccess = permissions !== null &&
    !permissions.isAdmin &&
    permissions.permissions.every(item => item.level === 0)

  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    let active = true

    async function load() {
      setLoading(true)
      setErrorKey(null)

      try {
        const result = await getProjects(controller.signal)
        if (active) setProjects(result)
      } catch (error) {
        if (!active) return

        if (sessionLost()) return

        setProjects([])
        setErrorKey(getErrorKey(error))
      } finally {
        if (active) setLoading(false)
      }
    }

    void load()

    return () => {
      active = false
      controller.abort()
    }
  }, [reload, sessionLost])

  function openCreate() {
    setErrorKey(null)
    setSuccessKey(null)
    setCreating(true)
  }

  // Sayfa kısayolları: n = yeni proje, r = yenile ("/" arama kutusuna gider).
  useHotkeys({
    n: () => { if (!blocked && canCreatePersonal && (isAdmin || view === 'mine')) openCreate() },
    r: () => { if (!blocked) setReload(current => current + 1) },
    '/': focusPageSearch,
  })

  function isMine(project: ProjectItem) {
    if (userId !== null) return project.ownerId === userId
    return currentUsername !== null && project.managerUsername === currentUsername
  }

  const searchText = search.trim().toLocaleLowerCase(language)
  const viewProjects = isAdmin ? projects : projects.filter(project =>
    view === 'mine'
      ? isMine(project)
      : !isMine(project) && (showExpired || !isExpired(project, now)))
  const visibleProjects = viewProjects
    .filter(isAdmin ? scopeTests[scope] : () => true)
    .filter(project => !searchText ||
      ((project.name ?? '') + ' ' + (project.description ?? '') + ' ' + project.managerUsername)
        .toLocaleLowerCase(language).includes(searchText))
    .sort(compareProjects(sort, language))

  function myRole(project: ProjectItem) {
    if (currentUsername !== null && project.managerUsername === currentUsername) return 'projects.roleManager'
    if (project.isMember) return 'projects.roleMember'
    return null
  }

  function progressPercent(project: ProjectItem) {
    return project.taskCount === 0 ? 0 : Math.round(project.completedCount * 100 / project.taskCount)
  }

  // Liste görünümü: kartlardaki bilgiler tek satırda.
  const listColumns: TableColumnsType<ProjectItem> = [
    {
      key: 'name',
      title: t('projects.name'),
      render: (_, project) => (
        <span className="projects__row-name">
          <Link to={`/projects/${project.id}`} className="projects__name">{project.name}</Link>
          {myRole(project) && <Tag color="purple">{t(myRole(project) ?? '')}</Tag>}
          {project.isPersonal && <Tag color="blue">{t('projects.personal')}</Tag>}
          {project.isClosed && <Tag color="red">{t('projects.closed')}</Tag>}
          {!project.isClosed && !isAdmin && view === 'joined' && isExpired(project, now) && <Tag>{t('projects.expired')}</Tag>}
        </span>
      ),
    },
    {
      key: 'manager',
      title: t('projects.manager'),
      responsive: ['md'],
      render: (_, project) => <UserLabel name={project.managerUsername} />,
    },
    {
      key: 'period',
      title: t('projects.period'),
      responsive: ['lg'],
      render: (_, project) => (
        <Tooltip title={formatDate(project.startDate, language) + ' – ' + formatDate(project.endDate, language)}>
          <span className="projects__row-period">{formatDay(project.startDate, language)} – {formatDay(project.endDate, language)}</span>
        </Tooltip>
      ),
    },
    {
      key: 'progress',
      title: t('projects.progress'),
      width: 200,
      render: (_, project) => (
        <Tooltip
          title={project.taskCount === 0
            ? t('projects.noTasksYet')
            : t('projects.progressText', { completed: project.completedCount, total: project.taskCount })}
        >
          <Progress
            size="small"
            percent={progressPercent(project)}
            status={project.taskCount > 0 && project.completedCount === project.taskCount ? 'success' : 'normal'}
            aria-label={t('projects.progress')}
          />
        </Tooltip>
      ),
    },
  ]

  return (
    <Page
      title={isAdmin ? t('projects.title') : t('projects.view.' + view)}
        description={loading ? undefined : t('projects.count', { count: viewProjects.length })}
        actions={
          <>
            <Button icon={<ReloadOutlined />} disabled={blocked} onClick={() => setReload(current => current + 1)}>
              {t('taskUi.refresh')}
            </Button>

            {canCreatePersonal && (isAdmin || view === 'mine') && (
              <Button type="primary" icon={<PlusOutlined />} disabled={blocked} onClick={openCreate}>
                {t('projects.newProject')}
              </Button>
            )}
          </>
        }
    >
      <NoticeStack
        notices={[
          errorKey && { type: 'error', title: t(errorKey) },
          successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
          hasNoAccess && !loading && projects.length === 0 && !errorKey &&
            { type: 'warning', title: t('projects.noAccess') },
        ]}
      />

      {(projects.length > 0 || !isAdmin) && (
        <div className="projects__toolbar">
          {isAdmin ? (
            <Segmented<Scope>
              value={scope}
              onChange={setScope}
              options={scopes.map(value => ({
                value,
                label: t('projects.scope.' + value) + ' · ' + projects.filter(scopeTests[value]).length,
              }))}
            />
          ) : (
            <Segmented<View>
              value={view}
              onChange={value => setQuery({ view: value === 'mine' ? undefined : value, expired: undefined })}
              options={views.map(value => ({ value, label: t('projects.view.' + value) }))}
            />
          )}

          {!isAdmin && view === 'joined' && (
            <Checkbox checked={showExpired} onChange={event => setShowExpired(event.target.checked)}>
              {t('projects.showExpired')}
            </Checkbox>
          )}

          <Input
            allowClear
            prefix={<SearchOutlined className="projects__search-icon" />}
            placeholder={t('projects.search')}
            aria-label={t('projects.search')}
            data-shortcut-search=""
            className="projects__search"
            value={search}
            onChange={event => setSearch(event.target.value)}
          />

          <Select<SortKey>
            aria-label={t('projects.sortBy')}
            className="projects__sort"
            value={sort}
            onChange={setSort}
            popupMatchSelectWidth={false}
            options={sortKeys.map(value => ({
              value,
              label: t('projects.sort.' + value),
            }))}
          />

          <Segmented<Layout>
            aria-label={t('projects.layout')}
            value={layout}
            onChange={setLayout}
            options={[
              { value: 'cards', icon: <AppstoreOutlined />, title: t('projects.layoutCards') },
              { value: 'list', icon: <UnorderedListOutlined />, title: t('projects.layoutList') },
            ]}
          />
        </div>
      )}

      {/* İlk yüklemede kart iskeletleri; sonraki yenilemelerde liste yerinde kalır. */}
      {loading && projects.length === 0 && (
        <div className="projects__grid" aria-hidden="true">
          {Array.from({ length: 6 }, (_, index) => (
            <div key={index} className="projects__card projects__card--skeleton">
              <Skeleton active title={{ width: '60%' }} paragraph={{ rows: 3 }} />
            </div>
          ))}
        </div>
      )}

      <Spin spinning={loading && projects.length > 0}>
        {visibleProjects.length > 0 && layout === 'list' ? (
          <Table<ProjectItem>
            rowKey="id"
            size="middle"
            className="projects__table"
            columns={listColumns}
            dataSource={visibleProjects}
            pagination={visibleProjects.length > 20 ? { pageSize: 20, showSizeChanger: false } : false}
            rowClassName={project =>
              'projects__row' +
              (project.isClosed ? ' projects__row--closed' : '') +
              (!isAdmin && view === 'joined' && isExpired(project, now) ? ' projects__row--expired' : '')}
            onRow={project => ({
              onClick: event => {
                if ((event.target as HTMLElement).closest('a')) return
                void navigate(`/projects/${project.id}`)
              },
            })}
          />
        ) : visibleProjects.length > 0 ? (
          <div className="projects__grid">
            {visibleProjects.map(project => (
              <article
                key={project.id}
                // Kartın tamamı panoyu açar; ayarlar ve üyeler pano içindeki Proje ayarlarında.
                onClick={event => {
                  if ((event.target as HTMLElement).closest('a')) return
                  navigate(`/projects/${project.id}`)
                }}
                className={
                  'projects__card' +
                  (project.isClosed ? ' projects__card--closed' : '') +
                  (!isAdmin && view === 'joined' && isExpired(project, now) ? ' projects__card--expired' : '')
                }
              >
                <div className="projects__top">
                  <Link to={`/projects/${project.id}`} className="projects__name">{project.name}</Link>
                  <span className="projects__tags">
                    {myRole(project) && <Tag color="purple">{t(myRole(project) ?? '')}</Tag>}
                    {project.isPersonal && <Tag color="blue">{t('projects.personal')}</Tag>}
                    {project.isClosed && <Tag color="red">{t('projects.closed')}</Tag>}
                    {!project.isClosed && !isAdmin && view === 'joined' && isExpired(project, now) && (
                      <Tag>{t('projects.expired')}</Tag>
                    )}
                  </span>
                </div>

                {project.description && (
                  <p className="projects__description">{project.description}</p>
                )}

                <dl className="projects__facts">
                  <dt>{t('projects.manager')}</dt>
                  <dd><UserLabel name={project.managerUsername} /></dd>

                  <dt>{t('projects.period')}</dt>
                  <dd>
                    <CalendarOutlined className="projects__fact-icon" aria-hidden="true" />
                    <Tooltip title={formatDate(project.startDate, language) + ' – ' + formatDate(project.endDate, language)}>
                      <span>{formatDay(project.startDate, language)} – {formatDay(project.endDate, language)}</span>
                    </Tooltip>
                  </dd>
                </dl>

                {/* İlerleme: silinmemiş görevlerden tamamlananların oranı. */}
                <div className="projects__progress">
                  <span className="projects__progress-label">
                    {project.taskCount === 0
                      ? t('projects.noTasksYet')
                      : t('projects.progressText', { completed: project.completedCount, total: project.taskCount })}
                  </span>
                  <Progress
                    size="small"
                    percent={project.taskCount === 0 ? 0 : Math.round(project.completedCount * 100 / project.taskCount)}
                    status={project.taskCount > 0 && project.completedCount === project.taskCount ? 'success' : 'normal'}
                    aria-label={t('projects.progress')}
                  />
                </div>
              </article>
            ))}
          </div>
        ) : !loading && viewProjects.length > 0 ? (
          <EmptyState
            bordered
            icon={<SearchOutlined />}
            title={t('projects.noMatch')}
            action={
              <Button onClick={() => setQuery({ q: undefined, scope: isAdmin ? 'all' : undefined })}>
                {t('projects.showAll')}
              </Button>
            }
          />
        ) : !loading && (
          <EmptyState
            bordered
            icon={<FolderOpenOutlined />}
            title={t('projects.empty')}
            description={canCreatePersonal && (isAdmin || view === 'mine') ? t('projects.emptyHint') : undefined}
            action={canCreatePersonal && (isAdmin || view === 'mine') && (
              <Button type="primary" icon={<PlusOutlined />} disabled={blocked} onClick={openCreate}>
                {t('projects.newProject')}
              </Button>
            )}
          />
        )}
      </Spin>

      {creating && (
        <ProjectEditor
          onCancel={() => setCreating(false)}
          onSaved={key => {
            setCreating(false)
            setSuccessKey(key)
            setReload(current => current + 1)
          }}
        />
      )}
    </Page>
  )
}
