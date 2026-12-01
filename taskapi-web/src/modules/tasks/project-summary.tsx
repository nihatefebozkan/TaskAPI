import { useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import { CheckCircleOutlined, ClockCircleOutlined, ExclamationCircleOutlined, UnorderedListOutlined } from '@ant-design/icons'
import { Progress, Skeleton, Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import { EmptyState, NoticeStack, Panel, UserLabel } from '../../components'
import { taskPriorityKeys, taskPriorityTagColors } from '../../common/task-labels'
import { TaskStates } from '../../types/task'
import type { ProjectSummary, SummaryTask } from '../../types/project'
import { getProjectSummary } from '../../utils/projects'
import { formatDay, parseDate } from '../../utils/date'
import { getErrorKey } from '../../utils/errors'
import { taskCode } from '../../utils/tasks'

type ProjectSummaryViewProps = {
  projectId: number
  /** Pano yenilenince (canlı değişiklik dahil) özet de yeniden yüklenir. */
  reloadKey: number
  onOpenTask: (id: number) => void
}

type StatProps = { icon: ReactNode; label: string; value: ReactNode; tone?: 'default' | 'danger' | 'success' }

function Stat({ icon, label, value, tone = 'default' }: StatProps) {
  return (
    <div className={'project-summary__stat project-summary__stat--' + tone}>
      <span className="project-summary__stat-icon" aria-hidden="true">{icon}</span>
      <span className="project-summary__stat-value">{value}</span>
      <span className="project-summary__stat-label">{label}</span>
    </div>
  )
}

/** Proje sayfası → Özet: yönetici proje geneli, üye kendi işleri. */
export default function ProjectSummaryView({ projectId, reloadKey, onOpenTask }: ProjectSummaryViewProps) {
  const { t, i18n } = useTranslation()
  const language = i18n.resolvedLanguage ?? 'tr'
  const [summary, setSummary] = useState<ProjectSummary | null>(null)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [now] = useState(() => Date.now())

  useEffect(() => {
    const controller = new AbortController()

    getProjectSummary(projectId, controller.signal)
      .then(result => { setErrorKey(null); setSummary(result) })
      .catch(error => { if (!controller.signal.aborted) setErrorKey(getErrorKey(error)) })

    return () => controller.abort()
  }, [projectId, reloadKey])

  function taskList(tasks: SummaryTask[], empty: string, showAssignee = false) {
    if (tasks.length === 0) return <EmptyState compact title={empty} />

    return (
      <ul className="project-summary__tasks">
        {tasks.map(task => {
          const overdue = task.state !== TaskStates.Completed && parseDate(task.dueDate).getTime() < now
          return (
            <li key={task.id}>
              <button type="button" className="project-summary__task" onClick={() => onOpenTask(task.id)}>
                <span className="project-summary__task-title">{task.title || taskCode(task.number)}</span>
                <span className="project-summary__task-meta">
                  <Tag>{task.columnName}</Tag>
                  <Tag color={taskPriorityTagColors[task.priority]}>{t(taskPriorityKeys[task.priority])}</Tag>
                  {showAssignee && (task.assigneeUsername
                    ? <UserLabel name={task.assigneeUsername} />
                    : <span className="project-summary__muted">{t('taskUi.unassigned')}</span>)}
                  <span className={overdue ? 'project-summary__overdue' : 'project-summary__muted'}>
                    {formatDay(task.dueDate, language)}
                  </span>
                </span>
              </button>
            </li>
          )
        })}
      </ul>
    )
  }

  if (errorKey) {
    return <NoticeStack notices={[{ type: 'error', title: t(errorKey) }]} />
  }

  if (!summary) {
    return <Panel><Skeleton active paragraph={{ rows: 6 }} /></Panel>
  }

  const maxCount = Math.max(1, ...summary.columns.map(column => column.count))

  return (
    <div className="project-summary">
      <div className="project-summary__stats">
        <Stat icon={<UnorderedListOutlined />} label={t('projectSummary.total')} value={summary.totalTasks} />
        <Stat icon={<CheckCircleOutlined />} label={t('projectSummary.completed')} value={summary.completedTasks} tone="success" />
        <Stat
          icon={<ExclamationCircleOutlined />}
          label={t('projectSummary.overdue')}
          value={summary.overdueCount}
          tone={summary.overdueCount > 0 ? 'danger' : 'default'}
        />
        <div className="project-summary__stat project-summary__stat--progress">
          <Progress type="circle" size={64} percent={summary.completionPercent} />
          <span className="project-summary__stat-label">{t('projectSummary.completion')}</span>
        </div>
      </div>

      <div className="project-summary__grid">
        <Panel title={t('projectSummary.byColumn')}>
          {summary.columns.length === 0 ? <EmptyState compact title={t('projectSummary.noTasks')} /> : (
            <ul className="project-summary__bars">
              {summary.columns.map(column => (
                <li key={column.id}>
                  <span className="project-summary__bar-label">{column.name}</span>
                  <Progress
                    percent={Math.round((column.count / maxCount) * 100)}
                    format={() => column.count}
                    status={column.kind === TaskStates.Completed ? 'success' : 'normal'}
                  />
                </li>
              ))}
            </ul>
          )}
        </Panel>

        {summary.isManagerView ? (
          <>
            <Panel title={t('projectSummary.workload')}>
              {summary.workload.length === 0 ? <EmptyState compact title={t('projectSummary.noAssigned')} /> : (
                <table className="project-summary__table">
                  <thead>
                    <tr>
                      <th scope="col">{t('taskUi.assignee')}</th>
                      <th scope="col">{t('projectSummary.open')}</th>
                      <th scope="col">{t('projectSummary.completed')}</th>
                      <th scope="col">{t('projectSummary.overdue')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {summary.workload.map(item => (
                      <tr key={item.userId}>
                        <td><UserLabel name={item.username} /></td>
                        <td>{item.open}</td>
                        <td>{item.completed}</td>
                        <td className={item.overdue > 0 ? 'project-summary__overdue' : undefined}>{item.overdue}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </Panel>

            <div className="project-summary__wide">
            <Panel title={t('projectSummary.recent')}>
              {summary.recent.length === 0 ? <EmptyState compact title={t('projectSummary.noTasks')} /> : (
                <ul className="project-summary__tasks">
                  {summary.recent.map(task => (
                    <li key={task.id}>
                      <button type="button" className="project-summary__task" onClick={() => onOpenTask(task.id)}>
                        <span className="project-summary__task-title">{task.title || taskCode(task.number)}</span>
                        <span className="project-summary__task-meta">
                          <Tag>{task.columnName}</Tag>
                          {task.updatedByUsername && <UserLabel name={task.updatedByUsername} />}
                          <span className="project-summary__muted">
                            <ClockCircleOutlined /> {task.updatedAt ? formatDay(task.updatedAt, language) : ''}
                          </span>
                        </span>
                      </button>
                    </li>
                  ))}
                </ul>
              )}
            </Panel>
            </div>
          </>
        ) : (
          <>
            <Panel title={t('projectSummary.myTasks')}>
              {taskList(summary.myTasks, t('projectSummary.noMyTasks'))}
            </Panel>
            <Panel title={t('projectSummary.waiting')}>
              {taskList(summary.waiting, t('projectSummary.noWaiting'))}
            </Panel>
            <Panel title={t('projectSummary.candidate')}>
              {taskList(summary.candidate, t('projectSummary.noCandidate'))}
            </Panel>
          </>
        )}
      </div>
    </div>
  )
}
