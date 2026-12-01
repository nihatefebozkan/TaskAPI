import type { ReactNode } from 'react'
import { useState } from 'react'
import {
  CalendarOutlined, DeleteOutlined, DownOutlined, EditOutlined, EllipsisOutlined,
  LinkOutlined, RightOutlined, UserOutlined,
} from '@ant-design/icons'
import { App, Button, Dropdown, Popconfirm, Select, Tag, Tooltip, Typography } from 'antd'
import { useTranslation } from 'react-i18next'
import { TaskStates } from '../../types/task'
import type { TaskItem, TaskState } from '../../types/task'
import type { ProjectColumn } from '../../types/project'
import type { ProjectLabel } from '../../types/comment'
import { formatDay, parseDate } from '../../utils/date'
import { taskCode } from '../../utils/tasks'
import { taskPriorityKeys, taskPriorityTagColors, taskStateKeys } from '../../common/task-labels'
import UserAvatar from '../user-avatar/user-avatar'
import './styles/index.css'

type TaskDetailProps = {
  task: TaskItem
  busy: boolean
  formatDate: (value: string) => string
  memberNames: Record<number, string>
  releaseLabel: string
  canMove: (task: TaskItem, state: TaskState) => boolean
  onMove: (state: TaskState) => void
  /** Verilirse durum menüsü projenin sütunlarını (adlarıyla) listeler ve onMoveColumn çağrılır. */
  columns?: ProjectColumn[]
  onMoveColumn?: (column: ProjectColumn) => void
  /** Ana sütunun sonuna eklenecek bölüm (ör. kaynak kodu teslimi). */
  extra?: ReactNode
  /** Açıklamanın altına eklenecek bölümler (ör. alt görevler, ekler). */
  sections?: ReactNode
  /** Etkinliğin altında gösterilecek yorumlar bölümü. */
  comments?: ReactNode
  /** Projenin etiketleri; verilirse Ayrıntılar'da Etiketler satırı çıkar. */
  labels?: ProjectLabel[]
  /** Verilirse (ve görev düzenlenebiliyorsa) etiketler buradan değiştirilir. */
  onLabelsChange?: (labelIds: number[]) => void
  onEdit: () => void
  onDelete: () => void
  onTake: () => void
  onRelease: () => void
}

const states = [TaskStates.Todo, TaskStates.InProgress, TaskStates.Completed]
const stateModifiers = ['todo', 'progress', 'done'] as const

/** "3 dakika önce" gibi göreli zaman; dile göre Intl ile yazılır. */
function relativeTime(value: string, now: number, language: string) {
  const seconds = Math.round((parseDate(value).getTime() - now) / 1000)
  const format = new Intl.RelativeTimeFormat(language, { numeric: 'auto' })
  const steps: [Intl.RelativeTimeFormatUnit, number][] = [
    ['year', 31536000], ['month', 2592000], ['week', 604800],
    ['day', 86400], ['hour', 3600], ['minute', 60],
  ]
  for (const [unit, size] of steps) {
    if (Math.abs(seconds) >= size) return format.format(Math.round(seconds / size), unit)
  }
  return format.format(seconds, 'second')
}

/** Satır: solda etiket, sağda değer (Jira tarzı ayrıntı listesi). */
function Field({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="task-detail__field">
      <dt>{label}</dt>
      <dd>{children}</dd>
    </div>
  )
}

/** Görev penceresi: solda başlık, açıklama ve etkinlik; sağda durum, işlemler ve ayrıntılar. */
export default function TaskDetail({
  task, busy, formatDate, memberNames, releaseLabel, canMove, onMove, columns, onMoveColumn, extra, sections, comments, labels, onLabelsChange, onEdit, onDelete, onTake, onRelease,
}: TaskDetailProps) {
  const { t, i18n } = useTranslation()
  const { message } = App.useApp()
  const [now] = useState(() => Date.now())
  const [detailsOpen, setDetailsOpen] = useState(true)
  const language = i18n.resolvedLanguage ?? 'tr'

  const done = task.state === TaskStates.Completed
  const overdue = !done && parseDate(task.dueDate).getTime() < now
  const useColumns = columns !== undefined && columns.length > 0 && onMoveColumn !== undefined
  const currentColumn = useColumns
    ? columns.find(column => column.id === task.columnId) ?? columns.find(column => column.kind === task.state)
    : undefined
  const moveTargets: { key: string; label: string; run: () => void }[] = useColumns
    ? columns
      .filter(column => column.id !== currentColumn?.id && canMove(task, column.kind))
      .map(column => ({ key: 'c' + column.id, label: column.name, run: () => onMoveColumn(column) }))
    : states
      .filter(state => state !== task.state && canMove(task, state))
      .map(state => ({ key: 's' + state, label: t(taskStateKeys[state]), run: () => onMove(state) }))
  const currentLabel = currentColumn?.name ?? t(taskStateKeys[task.state])

  async function copyLink() {
    try {
      await navigator.clipboard.writeText(window.location.href)
      message.success(t('taskUi.linkCopied'))
    } catch {
      message.error(t('errors.unexpected'))
    }
  }

  const activity = [
    { key: 'created', who: task.createdByUsername, when: task.createdAt, text: t('taskUi.activityCreated') },
    task.updatedAt && { key: 'updated', who: task.updatedByUsername, when: task.updatedAt, text: t('taskUi.activityUpdated') },
    task.completedAt && { key: 'completed', who: null, when: task.completedAt, text: t('taskUi.activityCompleted') },
  ].filter(Boolean) as { key: string; who: string | null; when: string; text: string }[]

  const stateButton = (
    <Button
      className={'task-detail__state task-detail__state--' + stateModifiers[task.state]}
      disabled={busy || moveTargets.length === 0}
    >
      {currentLabel}
      {moveTargets.length > 0 && <DownOutlined />}
    </Button>
  )

  return (
    <div className="task-detail">
      {/* Sol sütun: içerik */}
      <div className="task-detail__main">
        {/* Görev kodu: commit mesajına yazılınca commit bu göreve bağlanır. */}
        <Typography.Text
          className="task-detail__code"
          copyable={{ text: taskCode(task.number), tooltips: [t('taskUi.copyCode'), t('taskUi.codeCopied')] }}
        >
          {taskCode(task.number)}
        </Typography.Text>
        <h2 className="task-detail__title">{task.title || t('taskUi.details')}</h2>

        <section className="task-detail__section">
          <h3 className="task-detail__heading">{t('taskUi.description')}</h3>
          {task.description?.trim() ? (
            <p className="task-detail__description">{task.description}</p>
          ) : task.canEdit ? (
            <button type="button" className="task-detail__placeholder" disabled={busy} onClick={onEdit}>
              {t('taskUi.addDescription')}
            </button>
          ) : (
            <p className="task-detail__muted">{t('taskUi.noDescription')}</p>
          )}
        </section>

        {sections}

        <section className="task-detail__section">
          <h3 className="task-detail__heading">{t('taskUi.candidates')}</h3>
          {task.candidateIds.length > 0 ? (
            <ul className="task-detail__people">
              {task.candidateIds.map(id => (
                <li key={id}>
                  <UserAvatar name={memberNames[id] ?? '?'} size="sm" />
                  <span>{memberNames[id] ?? '—'}</span>
                </li>
              ))}
            </ul>
          ) : (
            <p className="task-detail__muted">{t('taskUi.noCandidates')}</p>
          )}
        </section>

        <section className="task-detail__section">
          <h3 className="task-detail__heading">{t('taskUi.activity')}</h3>
          <ol className="task-detail__activity">
            {activity.map(item => (
              <li key={item.key}>
                {item.who
                  ? <UserAvatar name={item.who} size="sm" />
                  : <span className="task-detail__dot" aria-hidden="true" />}
                <div>
                  <p>
                    {item.who && <strong>{item.who} </strong>}
                    {item.text}
                  </p>
                  <time dateTime={item.when} title={formatDate(item.when)}>
                    {relativeTime(item.when, now, language)}
                  </time>
                </div>
              </li>
            ))}
          </ol>
        </section>

        {comments}

        {extra}
      </div>

      {/* Sağ sütun: durum, işlemler, ayrıntılar */}
      <aside className="task-detail__side">
        <div className="task-detail__toolbar">
          {moveTargets.length > 0 ? (
            <Dropdown
              trigger={['click']}
              disabled={busy}
              menu={{
                items: moveTargets.map(target => ({ key: target.key, label: target.label })),
                onClick: ({ key }) => moveTargets.find(target => target.key === key)?.run(),
              }}
            >
              {stateButton}
            </Dropdown>
          ) : stateButton}

          <span className="task-detail__spacer" />

          <Tooltip title={t('taskUi.copyLink')}>
            <Button icon={<LinkOutlined />} aria-label={t('taskUi.copyLink')} onClick={() => { void copyLink() }} />
          </Tooltip>

          {task.canEdit && (
            <Tooltip title={t('taskUi.edit')}>
              <Button icon={<EditOutlined />} aria-label={t('taskUi.edit')} disabled={busy} onClick={onEdit} />
            </Tooltip>
          )}

          {task.canEdit && (
            <Popconfirm
              title={t('taskUi.delete')}
              description={t('taskUi.confirmDelete')}
              okText={t('taskUi.delete')}
              okButtonProps={{ danger: true }}
              cancelText={t('taskUi.cancel')}
              disabled={busy}
              onConfirm={onDelete}
            >
              <Tooltip title={t('taskUi.delete')}>
                <Button danger icon={<DeleteOutlined />} aria-label={t('taskUi.delete')} disabled={busy} />
              </Tooltip>
            </Popconfirm>
          )}

          {!task.canEdit && (
            <Button icon={<EllipsisOutlined />} aria-label={t('taskUi.actions')} disabled />
          )}
        </div>

        <section className="task-detail__card">
          <button
            type="button"
            className="task-detail__card-head"
            aria-expanded={detailsOpen}
            onClick={() => setDetailsOpen(open => !open)}
          >
            {detailsOpen ? <DownOutlined /> : <RightOutlined />}
            <span>{t('taskUi.details')}</span>
          </button>

          {detailsOpen && (
            <dl className="task-detail__fields">
              <Field label={t('taskUi.assignee')}>
                <div className="task-detail__assignee">
                  {task.assigneeUsername ? (
                    <span className="task-detail__person">
                      <UserAvatar name={task.assigneeUsername} size="sm" />
                      {task.assigneeUsername}
                    </span>
                  ) : (
                    <span className="task-detail__person task-detail__muted">
                      <span className="task-detail__empty-avatar"><UserOutlined /></span>
                      {t('taskUi.unassigned')}
                    </span>
                  )}

                  {task.canTake && (
                    <button type="button" className="task-detail__link" disabled={busy} onClick={onTake}>
                      {t('taskUi.assignToMe')}
                    </button>
                  )}

                  {task.canRelease && (
                    <Popconfirm
                      title={t(releaseLabel)}
                      description={t(releaseLabel + 'Confirm')}
                      okText={t(releaseLabel)}
                      cancelText={t('taskUi.cancel')}
                      disabled={busy}
                      onConfirm={onRelease}
                    >
                      <button type="button" className="task-detail__link" disabled={busy}>
                        {t(releaseLabel)}
                      </button>
                    </Popconfirm>
                  )}
                </div>
              </Field>

              {labels !== undefined && (
                <Field label={t('labels.title')}>
                  {task.canEdit && onLabelsChange && labels.length > 0 ? (
                    <Select
                      mode="multiple"
                      size="small"
                      className="task-detail__labels-select"
                      aria-label={t('labels.title')}
                      placeholder={t('labels.choose')}
                      disabled={busy}
                      value={task.labelIds ?? []}
                      onChange={onLabelsChange}
                      options={labels.map(label => ({ value: label.id, label: label.name }))}
                      tagRender={({ value, closable, onClose }) => {
                        const label = labels.find(item => item.id === value)
                        return (
                          <Tag color={label?.color} closable={closable} onClose={onClose} className="task-detail__label-tag">
                            {label?.name ?? value}
                          </Tag>
                        )
                      }}
                    />
                  ) : (task.labelIds ?? []).length > 0 ? (
                    <span className="task-detail__labels">
                      {labels
                        .filter(label => task.labelIds?.includes(label.id))
                        .map(label => <Tag key={label.id} color={label.color}>{label.name}</Tag>)}
                    </span>
                  ) : (
                    <span className="task-detail__muted">{t(labels.length === 0 ? 'labels.noneInProject' : 'labels.none')}</span>
                  )}
                </Field>
              )}

              <Field label={t('taskUi.priority')}>
                <Tag color={taskPriorityTagColors[task.priority]}>{t(taskPriorityKeys[task.priority])}</Tag>
              </Field>

              <Field label={t('taskUi.startDate')}>
                <span className="task-detail__date">
                  <CalendarOutlined />{formatDay(task.startDate, language)}
                </span>
              </Field>

              <Field label={t('taskUi.dueDate')}>
                <span className={'task-detail__date' + (overdue ? ' task-detail__date--overdue' : '')}>
                  <CalendarOutlined />{formatDay(task.dueDate, language)}
                </span>
                {overdue && <span className="task-detail__overdue">{t('taskUi.overdue')}</span>}
              </Field>

              <Field label={t('taskUi.reporter')}>
                {task.createdByUsername ? (
                  <span className="task-detail__person">
                    <UserAvatar name={task.createdByUsername} size="sm" />
                    {task.createdByUsername}
                  </span>
                ) : '—'}
              </Field>
            </dl>
          )}
        </section>

        <footer className="task-detail__meta">
          <span>
            {t('taskUi.createdAt')}{' '}
            <strong title={formatDate(task.createdAt)}>{relativeTime(task.createdAt, now, language)}</strong>
          </span>
          {task.updatedAt && (
            <span>
              {t('taskUi.updatedAt')}{' '}
              <strong title={formatDate(task.updatedAt)}>{relativeTime(task.updatedAt, now, language)}</strong>
            </span>
          )}
        </footer>
      </aside>
    </div>
  )
}
