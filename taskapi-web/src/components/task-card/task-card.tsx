import { useState } from 'react'
import { CalendarOutlined, CheckSquareOutlined, CommentOutlined, DeleteOutlined, PaperClipOutlined, UserOutlined } from '@ant-design/icons'
import { Button, Popconfirm, Tag, Tooltip } from 'antd'
import { useTranslation } from 'react-i18next'
import { TaskStates } from '../../types/task'
import type { TaskItem } from '../../types/task'
import type { ProjectLabel } from '../../types/comment'
import { parseDate } from '../../utils/date'
import { taskCode } from '../../utils/tasks'
import { taskPriorityKeys } from '../../common/task-labels'
import UserAvatar from '../user-avatar/user-avatar'
import './styles/index.css'


type TaskCardProps = {
  task: TaskItem
  dueDate: string
  disabled: boolean
  candidateNames: string[]
  /** Göreve takılı etiketler (sıralı). */
  labels?: ProjectLabel[]
  releaseLabel: string
  onDetails: () => void
  onEdit: () => void
  onDelete: () => Promise<void>
  onTake: () => void
  onRelease: () => void
}

export default function TaskCard({
  task, dueDate, disabled, candidateNames, labels = [], releaseLabel, onDetails, onEdit, onDelete, onTake, onRelease,
}: TaskCardProps) {
  const { t } = useTranslation()
  const done = task.state === TaskStates.Completed
  // Kartın açıldığı an referans alınır; liste her yenilendiğinde kartlar yeniden çizilir.
  const [now] = useState(() => Date.now())
  const overdue = !done && parseDate(task.dueDate).getTime() < now
  const hasActions = task.canTake || task.canEdit || task.canRelease

  return (
    <article
      title={t('taskUi.openDetails')}
      onClick={onDetails}
      className={
        'task-card task-card--priority-' + task.priority +
        (done ? ' task-card--done' : '') +
        (overdue ? ' task-card--overdue' : '')
      }
    >
      <div className="task-card__top">
        <span className="task-card__id">{taskCode(task.number)}</span>
        <span className={'task-card__priority task-card__priority--' + task.priority}>
          {t(taskPriorityKeys[task.priority] ?? 'errors.invalidResponse')}
        </span>
      </div>

      <h3 className="task-card__title">{task.title || '—'}</h3>

      {task.description?.trim() && (
        <p className="task-card__excerpt">{task.description.trim().split(/\r?\n/)[0]}</p>
      )}

      {labels.length > 0 && (
        <div className="task-card__labels">
          {labels.map(label => <Tag key={label.id} color={label.color}>{label.name}</Tag>)}
        </div>
      )}

      <div className="task-card__meta">
        <Tooltip title={t('taskUi.dueDate')}>
          <span className="task-card__line task-card__due">
            <CalendarOutlined aria-label={t('taskUi.dueDate')} />
            {dueDate}
            {overdue && <span className="task-card__overdue">{t('taskUi.overdue')}</span>}
          </span>
        </Tooltip>

        {(task.subTaskCount ?? 0) > 0 && (
          <Tooltip title={t('subtasks.title')}>
            <span
              className={'task-card__line task-card__subtasks' +
                (task.subTaskDoneCount === task.subTaskCount ? ' task-card__subtasks--done' : '')}
            >
              <CheckSquareOutlined aria-label={t('subtasks.title')} />
              {task.subTaskDoneCount ?? 0}/{task.subTaskCount}
            </span>
          </Tooltip>
        )}

        {(task.attachmentCount ?? 0) > 0 && (
          <Tooltip title={t('attachments.count', { count: task.attachmentCount })}>
            <span className="task-card__line task-card__comments">
              <PaperClipOutlined aria-label={t('attachments.title')} />
              {task.attachmentCount}
            </span>
          </Tooltip>
        )}

        {(task.commentCount ?? 0) > 0 && (
          <Tooltip title={t('comments.count', { count: task.commentCount })}>
            <span className="task-card__line task-card__comments">
              <CommentOutlined aria-label={t('comments.title')} />
              {task.commentCount}
            </span>
          </Tooltip>
        )}

        {task.assigneeUsername ? (
          <span className="task-card__line task-card__person">
            <UserAvatar name={task.assigneeUsername} size="sm" />
            {task.assigneeUsername}
          </span>
        ) : (
          <span className="task-card__line">
            <UserOutlined aria-hidden="true" />
            {t('taskUi.unassigned')}
          </span>
        )}
      </div>

      {task.assigneeId === null && candidateNames.length > 0 && (
        <div className="task-card__candidates">
          <strong>{t('taskUi.candidates')}</strong>
          <span className="task-card__avatars" aria-hidden="true">
            {candidateNames.map(name => (
              <UserAvatar key={name} name={name} size="sm" className="task-card__stacked" />
            ))}
          </span>
          <span className="task-card__candidate-names">{candidateNames.join(', ')}</span>
        </div>
      )}

      {/* Düğmelere (ve açtıkları onay kutularına) tıklamak kartı açmasın. İşlem yoksa alan çizilmez. */}
      {hasActions && (
      <div className="task-card__actions" onClick={event => event.stopPropagation()}>
        {task.canTake && (
          <Button size="small" type="primary" disabled={disabled} onClick={onTake}>
            {t('taskUi.take')}
          </Button>
        )}

        {task.canEdit && (
          <Button size="small" disabled={disabled} onClick={onEdit}>
            {t('taskUi.edit')}
          </Button>
        )}

        {task.canRelease && (
          <Popconfirm
            title={t(releaseLabel)}
            description={t(releaseLabel + 'Confirm')}
            okText={t(releaseLabel)}
            cancelText={t('taskUi.cancel')}
            disabled={disabled}
            onConfirm={onRelease}
          >
            <Button size="small" disabled={disabled}>
              {t(releaseLabel)}
            </Button>
          </Popconfirm>
        )}

        {task.canEdit && (
          <Popconfirm
            title={t('taskUi.delete')}
            description={t('taskUi.confirmDelete')}
            okButtonProps={{ danger: true }}
            okText={t('taskUi.delete')}
            cancelText={t('taskUi.cancel')}
            disabled={disabled}
            onConfirm={onDelete}
          >
            <Button
              size="small"
              type="text"
              danger
              disabled={disabled}
              icon={<DeleteOutlined />}
              aria-label={t('taskUi.delete')}
              className="task-card__delete"
            />
          </Popconfirm>
        )}
      </div>
      )}
    </article>
  )
}