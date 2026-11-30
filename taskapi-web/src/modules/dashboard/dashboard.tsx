import { useCallback, useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import {
  ClockCircleOutlined, FolderOutlined, ReloadOutlined, UnorderedListOutlined, UserAddOutlined, WarningOutlined,
} from '@ant-design/icons'
import { Alert, Button, Segmented, Select, Skeleton, Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { useCurrentUsername } from '../../context/current-user'
import { useSessionCheck } from '../../context/use-session-check'
import { taskPriorityKeys, taskPriorityTagColors, taskStateKeys } from '../../common/task-labels'
import type { DashboardSummary, DashboardTask } from '../../types/dashboard'
import { getDashboardSummary } from '../../utils/dashboard'
import { formatDay, parseDate } from '../../utils/date'
import DonutChart from '../../components/donut-chart/donut-chart'
import EmptyState from '../../components/empty-state/empty-state'
import Page from '../../components/page/page'
import Panel from '../../components/panel/panel'
import './styles/index.css'

const dayMs = 24 * 60 * 60 * 1000

type StatCardProps = {
  icon: ReactNode
  label: ReactNode
  value: ReactNode
  tone?: 'default' | 'danger' | 'candidate'
}

function StatCard({ icon, label, value, tone = 'default' }: StatCardProps) {
  return (
    <div className={`dashboard__stat dashboard__stat--${tone}`}>
      <span className="dashboard__stat-icon" aria-hidden="true">{icon}</span>
      <span className="dashboard__stat-text">
        <span className="dashboard__stat-label">{label}</span>
        <strong className="dashboard__stat-value">{value}</strong>
      </span>
    </div>
  )
}

export default function DashboardPage() {
  const { t, i18n } = useTranslation()
  const navigate = useNavigate()
  const username = useCurrentUsername()
  const sessionLost = useSessionCheck()
  const language = i18n.resolvedLanguage ?? 'tr'

  const [data, setData] = useState<DashboardSummary | null>(null)
  const [filtered, setFiltered] = useState<DashboardSummary | null>(null)
  const [failed, setFailed] = useState(false)
  const [reloadKey, setReloadKey] = useState(0)
  const [projectFilter, setProjectFilter] = useState<number | 'all'>('all')
  const [scope, setScope] = useState<'mine' | 'managed'>('mine')
  const managed = scope === 'managed'
  const [now] = useState(() => Date.now())

  // Genel özet: kartlar ve listeler bütün projeler için tek istekten gelir.
  useEffect(() => {
    const controller = new AbortController()

    getDashboardSummary(undefined, controller.signal, managed)
      .then(result => { setFailed(false); setData(result) })
      .catch(() => {
        if (controller.signal.aborted || sessionLost()) return
        setFailed(true)
      })

    return () => controller.abort()
  }, [reloadKey, sessionLost, managed])

  // Proje seçilince yalnız halka grafiği o projenin sayılarıyla yenilenir.
  useEffect(() => {
    if (projectFilter === 'all') return
    const controller = new AbortController()

    getDashboardSummary(projectFilter, controller.signal, managed)
      .then(setFiltered)
      .catch(() => { if (!controller.signal.aborted) setFiltered(null) })

    return () => controller.abort()
  }, [projectFilter, reloadKey, managed])

  const reload = useCallback(() => {
    setData(null)
    setFiltered(null)
    setReloadKey(key => key + 1)
  }, [])

  // Görünüm değişince proje listesi de değişir; seçili proje sıfırlanır.
  function changeScope(next: 'mine' | 'managed') {
    setScope(next)
    setProjectFilter('all')
    setData(null)
    setFiltered(null)
  }

  const chart = projectFilter === 'all' ? data : filtered
  const counts = chart ? [chart.todoCount, chart.inProgressCount, chart.completedCount] : [0, 0, 0]
  const chartTotal = counts[0] + counts[1] + counts[2]
  const openCount = data ? data.todoCount + data.inProgressCount : 0

  function openTask(task: DashboardTask) {
    void navigate(`/projects/${task.projectId}?task=${task.id}`)
  }

  function remaining(task: DashboardTask) {
    const days = Math.ceil((parseDate(task.dueDate).getTime() - now) / dayMs)
    if (days < 0) return <Tag color="red">{t('dashboard.overdueDays', { count: -days })}</Tag>
    if (days === 0) return <Tag color="orange">{t('dashboard.dueToday')}</Tag>
    return <Tag color={days <= 3 ? 'gold' : 'default'}>{t('dashboard.daysLeft', { count: days })}</Tag>
  }

  function taskList(tasks: DashboardTask[], empty: ReactNode, showRemaining: boolean) {
    if (tasks.length === 0) return <EmptyState compact title={empty} />

    return (
      <ul className="dashboard__list">
        {tasks.map(task => (
          <li key={task.id}>
            <button type="button" className="dashboard__task" onClick={() => openTask(task)}>
              <span className="dashboard__task-main">
                <span className="dashboard__task-title">{task.title || `#${task.id}`}</span>
                <span className="dashboard__task-meta">
                  {task.projectName} · {formatDay(task.dueDate, language)}
                </span>
              </span>
              <span className="dashboard__task-side">
                <Tag color={taskPriorityTagColors[task.priority]}>{t(taskPriorityKeys[task.priority])}</Tag>
                {showRemaining && remaining(task)}
              </span>
            </button>
          </li>
        ))}
      </ul>
    )
  }

  const loading = data === null && !failed
  const stateColors = ['var(--app-muted)', 'var(--app-primary)', 'var(--app-success)']

  return (
    <Page
      title={t('dashboard.title')}
      description={username ? t('dashboard.greeting', { name: username }) : t('dashboard.hint')}
      className="dashboard"
      actions={
        <>
          {(data?.hasManagedProjects || managed) && (
            <Segmented
              value={scope}
              onChange={value => changeScope(value as 'mine' | 'managed')}
              disabled={loading}
              aria-label={t('dashboard.scope')}
              options={[
                { value: 'mine', label: t('dashboard.scopeMine') },
                { value: 'managed', label: t('dashboard.scopeManaged') },
              ]}
            />
          )}
          <Button icon={<ReloadOutlined />} onClick={reload} disabled={loading}>
            {t('taskUi.refresh')}
          </Button>
        </>
      }
    >
      {failed && (
        <Alert
          type="error"
          showIcon
          title={t('dashboard.loadFailed')}
          action={<Button onClick={reload}>{t('crash.retry')}</Button>}
        />
      )}

      {loading ? (
        <div className="dashboard__stats">
          {[0, 1, 2, 3].map(key => (
            <div key={key} className="dashboard__stat"><Skeleton active paragraph={false} /></div>
          ))}
        </div>
      ) : data && (
        <div className="dashboard__stats">
          <StatCard
            icon={<FolderOutlined />}
            label={t(managed ? 'dashboard.managedProjects' : 'dashboard.projects')}
            value={data.projectCount}
          />
          <StatCard icon={<UnorderedListOutlined />} label={t(managed ? 'dashboard.managedOpenTasks' : 'dashboard.openTasks')} value={openCount} />
          <StatCard
            icon={<WarningOutlined />}
            label={t('dashboard.overdue')}
            value={data.overdueCount}
            tone={data.overdueCount > 0 ? 'danger' : 'default'}
          />
          <StatCard
            icon={<UserAddOutlined />}
            label={t('dashboard.candidates')}
            value={data.candidateCount}
            tone="candidate"
          />
        </div>
      )}

      <div className="dashboard__grid">
        <Panel
          title={t(managed ? 'dashboard.managedTasks' : 'dashboard.myTasks')}
          description={t(managed ? 'dashboard.managedTasksHint' : 'dashboard.myTasksHint')}
          extra={
            <Select
              size="middle"
              value={projectFilter}
              onChange={setProjectFilter}
              disabled={!data}
              popupMatchSelectWidth={false}
              aria-label={t('dashboard.projectFilter')}
              className="dashboard__filter"
              options={[
                { value: 'all', label: t('dashboard.allProjects') },
                ...(data?.projects ?? []).map(project => ({
                  value: project.id,
                  label: project.name,
                })),
              ]}
            />
          }
        >
          {loading || !chart ? <Skeleton active /> : (
            chartTotal === 0 ? (
              <EmptyState compact title={t('dashboard.noTasks')} />
            ) : (
              <DonutChart
                label={t(managed ? 'dashboard.managedTasks' : 'dashboard.myTasks')}
                total={chartTotal}
                caption={t('dashboard.total')}
                segments={counts.map((value, state) => ({
                  key: String(state),
                  label: t(taskStateKeys[state]),
                  value,
                  color: stateColors[state],
                }))}
              />
            )
          )}
        </Panel>

        <Panel
          title={t('dashboard.upcoming')}
          description={t(managed ? 'dashboard.managedUpcomingHint' : 'dashboard.upcomingHint')}
        >
          {loading ? <Skeleton active /> : data && taskList(data.upcoming, t('dashboard.noUpcoming'), true)}
        </Panel>

        <Panel
          title={
            <span className="dashboard__panel-title">
              <ClockCircleOutlined aria-hidden="true" /> {t('dashboard.candidateTasks')}
            </span>
          }
          description={t('dashboard.candidateHint')}
        >
          {loading ? <Skeleton active /> : data && taskList(data.candidates, t('dashboard.noCandidates'), true)}
        </Panel>
      </div>
    </Page>
  )
}
