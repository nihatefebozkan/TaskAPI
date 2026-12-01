import { useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { ReloadOutlined } from '@ant-design/icons'
import { Button, Checkbox, Input, Select, Table, Tag } from 'antd'
import type { TableColumnsType, TableProps } from 'antd'
import { useTranslation } from 'react-i18next'
import { useSessionCheck } from '../../context/use-session-check'
import { pickQuery, queryNumber, useQueryState } from '../../context/use-query-state'
import { Dialog, EmptyState, NoticeStack, Page, Panel, TaskDetail, UserLabel } from '../../components'
import { taskPriorityKeys, taskPriorityTagColors, taskStateKeys } from '../../common/task-labels'
import { TaskPriorities, TaskStates } from '../../types/task'
import type { AdminTaskFilters, AdminTaskItem, TaskPriority, TaskState } from '../../types/task'
import type { ProjectItem } from '../../types/project'
import { getAdminTasks, taskCode } from '../../utils/tasks'
import { getProjects } from '../../utils/projects'
import { formatDate, formatDay } from '../../utils/date'
import { getErrorKey } from '../../utils/errors'
import './styles/index.css'

const sortKeys = ['dueDate', 'title', 'createdAt', 'priority'] as const
const sortOrders = ['ascend', 'descend'] as const
const pageSizes = ['20', '50', '100'] as const
const deletedState = 'deleted'

/** Yalnız admin: bütün projelerin görevleri, silinenler dahil; salt okunur. */
export default function AdminTasksPage() {
  const { t, i18n } = useTranslation()
  const sessionLost = useSessionCheck()
  const language = i18n.resolvedLanguage ?? 'tr'
  const [query, setQuery] = useQueryState()
  const [items, setItems] = useState<AdminTaskItem[]>([])
  const [total, setTotal] = useState(0)
  const [projects, setProjects] = useState<ProjectItem[]>([])
  const [loading, setLoading] = useState(true)
  const [reload, setReload] = useState(0)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [search, setSearch] = useState(query.q ?? '')
  const [selected, setSelected] = useState<AdminTaskItem | null>(null)

  const sortKey = pickQuery(query.sort, sortKeys, 'dueDate')
  const sortOrder = pickQuery(query.order, sortOrders, 'ascend')
  const page = queryNumber(query.page) ?? 1
  const pageSize = pickQuery(query.size, pageSizes, '20')

  // Durum süzgecinde "Silinenler" yalnız silinenler dahil edilince seçilebilir.
  const includeDeleted = query.deleted === '1'
  const onlyDeleted = includeDeleted && query.state === deletedState

  const filters = useMemo<AdminTaskFilters>(() => ({
    projectId: queryNumber(query.project),
    state: query.state !== undefined && query.state !== '' && query.state !== deletedState
      ? Number(query.state) as TaskState : undefined,
    onlyDeleted: onlyDeleted || undefined,
    priority: query.priority !== undefined && query.priority !== '' ? Number(query.priority) as TaskPriority : undefined,
    search: query.q || undefined,
    includeDeleted,
    sortBy: sortKey,
    descending: sortOrder === 'descend',
    page,
    size: Number(pageSize),
  }), [query.project, query.state, query.priority, query.q, includeDeleted, onlyDeleted, sortKey, sortOrder, page, pageSize])

  // Tablo gövdesi pencerenin kalan yüksekliği kadar; sayfa değil, yalnız görev listesi kayar.
  const tableRef = useRef<HTMLDivElement>(null)
  const [bodyHeight, setBodyHeight] = useState(400)

  useLayoutEffect(() => {
    function measure() {
      const top = tableRef.current?.getBoundingClientRect().top ?? 0
      const reserved = 56 + 64 + 32 // tablo başlığı + sayfalama + alt boşluk
      setBodyHeight(Math.max(280, Math.round(window.innerHeight - top - reserved)))
    }

    measure()
    window.addEventListener('resize', measure)
    return () => window.removeEventListener('resize', measure)
  }, [errorKey])

  useEffect(() => {
    const controller = new AbortController()
    getProjects(controller.signal).then(setProjects).catch(() => setProjects([]))
    return () => controller.abort()
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    let active = true

    async function load() {
      setLoading(true)
      setErrorKey(null)

      try {
        const result = await getAdminTasks(filters, controller.signal)
        if (!active) return
        setItems(result.items)
        setTotal(result.totalCount)
      } catch (error) {
        if (!active || sessionLost()) return
        setItems([])
        setTotal(0)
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
  }, [filters, reload, sessionLost])

  const handleTableChange: TableProps<AdminTaskItem>['onChange'] = (pagination, _filters, sorter) => {
    const current = Array.isArray(sorter) ? sorter[0] : sorter
    const key = current?.order ? String(current.columnKey) : undefined

    setQuery({
      sort: key && key !== 'dueDate' ? key : undefined,
      order: key && current.order !== 'ascend' ? current.order : undefined,
      page: pagination.current && pagination.current > 1 ? pagination.current : undefined,
      size: pagination.pageSize && String(pagination.pageSize) !== '20' ? pagination.pageSize : undefined,
    })
  }

  const sortOrderOf = (key: typeof sortKeys[number]) => (sortKey === key ? sortOrder : null)

  const columns: TableColumnsType<AdminTaskItem> = [
    {
      key: 'title',
      title: t('taskUi.title'),
      sorter: true,
      sortOrder: sortOrderOf('title'),
      render: (_, item) => (
        <div className="admin-tasks__title">
          <span>{item.task.title || '—'}</span>
          <span className="admin-tasks__id">{taskCode(item.task.number)}</span>
        </div>
      ),
    },
    {
      key: 'project',
      title: t('adminTasks.project'),
      render: (_, item) => (
        <span className="admin-tasks__project">
          {item.projectName || '—'}
          {item.projectIsClosed && <Tag>{t('projects.closed')}</Tag>}
        </span>
      ),
    },
    {
      key: 'state',
      title: t('taskUi.state'),
      render: (_, item) => item.task.deletedAt
        ? <Tag color="red">{t('adminTasks.deleted')}</Tag>
        : <Tag>{t(taskStateKeys[item.task.state])}</Tag>,
    },
    {
      key: 'priority',
      title: t('taskUi.priority'),
      sorter: true,
      sortOrder: sortOrderOf('priority'),
      render: (_, item) => (
        <Tag color={taskPriorityTagColors[item.task.priority]}>{t(taskPriorityKeys[item.task.priority])}</Tag>
      ),
    },
    {
      key: 'assignee',
      title: t('taskUi.assignee'),
      render: (_, item) => item.task.assigneeUsername
        ? <UserLabel name={item.task.assigneeUsername} />
        : <span className="admin-tasks__muted">{t('taskUi.unassigned')}</span>,
    },
    {
      key: 'dueDate',
      title: t('taskUi.dueDate'),
      sorter: true,
      sortOrder: sortOrderOf('dueDate'),
      render: (_, item) => formatDay(item.task.dueDate, language),
    },
    {
      key: 'createdAt',
      title: t('taskUi.createdAt'),
      sorter: true,
      sortOrder: sortOrderOf('createdAt'),
      responsive: ['lg'],
      render: (_, item) => formatDay(item.task.createdAt, language),
    },
  ]

  return (
    <Page
      title={t('adminTasks.title')}
      description={t('adminTasks.hint')}
      actions={
        <Button icon={<ReloadOutlined />} disabled={loading} onClick={() => setReload(current => current + 1)}>
          {t('taskUi.refresh')}
        </Button>
      }
    >
      <div className="admin-tasks__filters" role="group" aria-label={t('taskUi.filters')}>
        <Input.Search
          allowClear
          className="admin-tasks__search"
          placeholder={t('taskUi.search')}
          value={search}
          onChange={event => setSearch(event.target.value)}
          onSearch={value => setQuery({ q: value.trim(), page: undefined })}
        />
        <Select
          allowClear
          showSearch
          optionFilterProp="label"
          className="admin-tasks__select"
          placeholder={t('adminTasks.allProjects')}
          value={filters.projectId}
          options={projects.map(project => ({ value: project.id, label: project.name }))}
          onChange={value => setQuery({ project: value, page: undefined })}
        />
        <Select<TaskState | typeof deletedState>
          allowClear
          className="admin-tasks__select"
          placeholder={t('taskUi.state')}
          value={onlyDeleted ? deletedState : filters.state}
          options={[
            ...Object.values(TaskStates).map(state => ({ value: state as TaskState | typeof deletedState, label: t(taskStateKeys[state]) })),
            ...(includeDeleted ? [{ value: deletedState, label: t('adminTasks.deletedOnly') }] : []),
          ]}
          onChange={value => setQuery({ state: value, page: undefined })}
        />
        <Select
          allowClear
          className="admin-tasks__select"
          placeholder={t('taskUi.priority')}
          value={filters.priority}
          options={Object.values(TaskPriorities).map(priority => ({ value: priority, label: t(taskPriorityKeys[priority]) }))}
          onChange={value => setQuery({ priority: value, page: undefined })}
        />
        <Checkbox
          checked={includeDeleted}
          onChange={event => setQuery({
            deleted: event.target.checked ? 1 : undefined,
            // Silinenler gizlenince "Silinenler" durumu da düşer.
            state: !event.target.checked && query.state === deletedState ? undefined : query.state,
            page: undefined,
          })}
        >
          {t('adminTasks.includeDeleted')}
        </Checkbox>
      </div>

      <NoticeStack notices={[errorKey && { type: 'error', title: t(errorKey) }]} />

      <Panel flush>
        <div ref={tableRef}>
        <Table<AdminTaskItem>
          rowKey={item => item.task.id}
          columns={columns}
          dataSource={items}
          loading={loading}
          scroll={{ x: 'max-content', y: bodyHeight }}
          rowClassName={item => 'admin-tasks__row' + (item.task.deletedAt ? ' admin-tasks__row--deleted' : '')}
          onRow={item => ({ onClick: () => setSelected(item) })}
          locale={{ emptyText: <EmptyState compact title={t('adminTasks.empty')} /> }}
          pagination={{
            current: page,
            pageSize: Number(pageSize),
            total,
            showSizeChanger: true,
            pageSizeOptions: [...pageSizes],
            showTotal: count => t('adminTasks.total', { count }),
          }}
          onChange={handleTableChange}
        />
        </div>
      </Panel>

      <Dialog
        open={selected !== null}
        width={1080}
        title={selected ? selected.projectName + ' / #' + selected.task.id : ''}
        footer={null}
        onCancel={() => setSelected(null)}
      >
        {selected && (
          <TaskDetail
            task={selected.task}
            busy={false}
            formatDate={value => formatDate(value, language)}
            memberNames={{}}
            releaseLabel="taskUi.release"
            canMove={() => false}
            onMove={() => {}}
            onEdit={() => {}}
            onDelete={() => {}}
            onTake={() => {}}
            onRelease={() => {}}
          />
        )}
      </Dialog>
    </Page>
  )
}
