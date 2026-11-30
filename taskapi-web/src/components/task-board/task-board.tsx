import { useState } from 'react'
import type { CSSProperties, ReactNode } from 'react'
import {
  DndContext, DragOverlay, KeyboardSensor, PointerSensor, TouchSensor,
  useDraggable, useDroppable, useSensor, useSensors,
} from '@dnd-kit/core'
import type { DragEndEvent, DragStartEvent } from '@dnd-kit/core'
import { PlusOutlined } from '@ant-design/icons'
import { Button, Grid, Skeleton, Spin, Tooltip } from 'antd'
import { useTranslation } from 'react-i18next'
import { TaskStates } from '../../types/task'
import type { ProjectColumn } from '../../types/project'
import type { ProjectLabel } from '../../types/comment'
import type { TaskItem, TaskState } from '../../types/task'
import EmptyState from '../empty-state/empty-state'
import TaskCard from '../task-card/task-card'
import './styles/index.css'

type TaskBoardProps = {
  /** Projenin sütunları (sıralı). Görevler columnId'ye göre dağıtılır. */
  columns: ProjectColumn[]
  tasks: TaskItem[]
  loading: boolean
  disabled: boolean
  formatDueDate: (value: string) => string
  memberNames: Record<number, string>
  /** Proje etiketleri; kartlarda görevin etiketleri gösterilir. */
  labels?: ProjectLabel[]
  canManage: boolean
  canMove: (task: TaskItem, state: TaskState) => boolean
  /** Taşınamayan bir kart için kullanıcıya gösterilecek açıklama; yoksa null. */
  lockReason?: (task: TaskItem) => string | null
  onMove: (id: number, column: ProjectColumn) => void
  onDetails: (id: number) => void
  onEdit: (id: number) => void
  onDelete: (id: number) => Promise<void>
  onTake: (id: number) => void
  onRelease: (id: number) => void
  /** Verilirse Yapılacak sütununun başlığında hızlı görev ekleme düğmesi çıkar. */
  onCreate?: () => void
}

// Tamamlanan sütunu uzamasın: en son tamamlananlar görünür, gerisi istenince açılır.
const completedPreview = 5

function DroppableColumn({ id, allowed, children }: { id: string; allowed: boolean; children: ReactNode }) {
  const { setNodeRef, isOver } = useDroppable({ id, disabled: !allowed })

  return (
    <section
      ref={setNodeRef}
      className={
        'task-board__column' +
        (allowed ? ' task-board__column--allowed' : '') +
        (isOver ? ' task-board__column--over' : '')
      }
    >
      {children}
    </section>
  )
}

type ColumnTabProps = {
  column: ProjectColumn
  count: number
  active: boolean
  allowed: boolean
  onSelect: () => void
}

/** Telefonda üst şeritteki aşama düğmesi; sürüklenen kart üstüne bırakılınca o aşamaya taşınır. */
function ColumnTab({ column, count, active, allowed, onSelect }: ColumnTabProps) {
  const { setNodeRef, isOver } = useDroppable({ id: 'column-' + column.id, disabled: !allowed })

  return (
    <button
      ref={setNodeRef}
      type="button"
      role="tab"
      aria-selected={active}
      className={
        'task-board__tab' +
        (active ? ' task-board__tab--active' : '') +
        (allowed ? ' task-board__tab--allowed' : '') +
        (isOver ? ' task-board__tab--over' : '')
      }
      onClick={onSelect}
    >
      <span className={'task-board__dot task-board__dot--' + column.kind} aria-hidden="true" />
      <span className="task-board__tab-name">{column.name}</span>
      <span className="task-board__count">{count}</span>
    </button>
  )
}

type DraggableCardProps = {
  task: TaskItem
  enabled: boolean
  onOpen: () => void
  lockReason: string | null
  children: ReactNode
}

function DraggableCard({ task, enabled, onOpen, lockReason, children }: DraggableCardProps) {
  const { setNodeRef, setActivatorNodeRef, attributes, listeners, isDragging } =
    // Kartın içinde düğmeler olduğu için kapsayıcı 'button' değil 'group' olarak duyurulur.
    useDraggable({ id: task.id, disabled: !enabled, attributes: { role: 'group' } })

  const card = (
    <div
      ref={node => {
        setNodeRef(node)
        setActivatorNodeRef(node)
      }}
      {...attributes}
      {...listeners}
      // Enter detayı açar; sürükleme klavyede Boşluk ile başlar.
      onKeyDown={event => {
        if (event.key === 'Enter' && event.target === event.currentTarget) {
          event.preventDefault()
          onOpen()
          return
        }
        listeners?.onKeyDown?.(event)
      }}
      className={
        'task-board__draggable' +
        (isDragging ? ' task-board__draggable--dragging' : '') +
        (!enabled && lockReason ? ' task-board__draggable--locked' : '')
      }
    >
      {children}
    </div>
  )

  if (enabled || !lockReason) return card

  return (
    <Tooltip title={lockReason} placement="top" mouseEnterDelay={0.4}>
      {card}
    </Tooltip>
  )
}

export default function TaskBoard({
  columns, tasks, loading, disabled, formatDueDate, memberNames, labels = [], canManage, canMove, lockReason, onMove,
  onDetails, onEdit, onDelete, onTake, onRelease, onCreate,
}: TaskBoardProps) {
  const { t } = useTranslation()
  const [showAllCompleted, setShowAllCompleted] = useState(false)
  const [activeId, setActiveId] = useState<number | null>(null)
  const activeTask = tasks.find(task => task.id === activeId) ?? null
  // Telefonda tek aşama ekranı kaplar; aşamalar üstteki şeritten seçilir.
  const phone = Grid.useBreakpoint().md === false
  const [selectedColumnId, setSelectedColumnId] = useState<number | null>(null)
  const visibleColumnId = columns.some(column => column.id === selectedColumnId) ? selectedColumnId : columns[0]?.id ?? null

  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 8 } }),
    useSensor(TouchSensor, { activationConstraint: { delay: 250, tolerance: 8 } }),
    useSensor(KeyboardSensor, {
      keyboardCodes: { start: ['Space'], cancel: ['Escape'], end: ['Space', 'Enter'] },
    }),
  )

  // Sütunu olmayan (eski) görev, durumuna uyan ilk sütunda gösterilir.
  function columnIdOf(task: TaskItem) {
    if (task.columnId !== null && columns.some(column => column.id === task.columnId)) return task.columnId
    return (columns.find(column => column.kind === task.state) ?? columns[0])?.id ?? null
  }

  function canDropOn(task: TaskItem, column: ProjectColumn) {
    return column.id !== columnIdOf(task) && canMove(task, column.kind)
  }

  function canDrag(task: TaskItem) {
    return !disabled && columns.some(column => canDropOn(task, column))
  }

  function columnName(overId: string | number) {
    return columns.find(column => 'column-' + column.id === String(overId))?.name ?? ''
  }

  function handleDragStart(event: DragStartEvent) {
    setActiveId(Number(event.active.id))
  }

  function handleDragEnd(event: DragEndEvent) {
    setActiveId(null)

    const task = tasks.find(item => item.id === Number(event.active.id))
    const column = columns.find(item => 'column-' + item.id === String(event.over?.id))

    if (task && column && canDropOn(task, column)) {
      onMove(task.id, column)
    }
  }

  function renderCard(task: TaskItem) {
    return (
      <TaskCard
        task={task}
        dueDate={formatDueDate(task.dueDate)}
        disabled={disabled}
        candidateNames={task.candidateIds.map(id => memberNames[id] ?? '#' + id)}
        labels={labels.filter(label => task.labelIds?.includes(label.id))}
        releaseLabel={canManage ? 'taskUi.unassign' : 'taskUi.release'}
        onDetails={() => onDetails(task.id)}
        onEdit={() => onEdit(task.id)}
        onDelete={() => onDelete(task.id)}
        onTake={() => onTake(task.id)}
        onRelease={() => onRelease(task.id)}
      />
    )
  }

  return (
    <Spin spinning={loading && tasks.length > 0}>
      <DndContext
        sensors={sensors}
        onDragStart={handleDragStart}
        onDragEnd={handleDragEnd}
        onDragCancel={() => setActiveId(null)}
        accessibility={{
          screenReaderInstructions: { draggable: t('taskUi.dragInstructions') },
          announcements: {
            onDragStart: () => t('taskUi.dragStarted'),
            onDragOver: ({ over }) => over ? t('taskUi.dragOver', { column: columnName(over.id) }) : undefined,
            onDragEnd: ({ over }) => over ? t('taskUi.dragDropped', { column: columnName(over.id) }) : t('taskUi.dragCancelled'),
            onDragCancel: () => t('taskUi.dragCancelled'),
          },
        }}
      >
        {/* Klavyeyle bir karta gelince görünür; fare kullanıcısını meşgul etmez. */}
        <p className="task-board__keyhint" aria-hidden="true">
          <kbd>Space</kbd> {t('taskUi.dragInstructions')}
        </p>
        {phone && columns.length > 0 && (
          <div className="task-board__tabs" role="tablist" aria-label={t('taskUi.columns')}>
            {columns.map(column => (
              <ColumnTab
                key={column.id}
                column={column}
                count={tasks.filter(task => columnIdOf(task) === column.id).length}
                active={column.id === visibleColumnId}
                allowed={activeTask !== null && canDropOn(activeTask, column)}
                onSelect={() => setSelectedColumnId(column.id)}
              />
            ))}
          </div>
        )}
        <div
          className={'task-board' + (phone ? ' task-board--single' : '')}
          style={{ '--board-columns': Math.max(columns.length, 1) } as CSSProperties}
        >
          {columns.map((column, index) => {
            if (phone && column.id !== visibleColumnId) return null
            const label = column.name
            const allColumnTasks = tasks.filter(task => columnIdOf(task) === column.id)
            const completed = column.kind === TaskStates.Completed
            const sortedTasks = completed
              ? [...allColumnTasks].sort((a, b) => (b.completedAt ?? '').localeCompare(a.completedAt ?? ''))
              : allColumnTasks
            const hiddenCount = completed && !showAllCompleted
              ? Math.max(0, sortedTasks.length - completedPreview)
              : 0
            const columnTasks = hiddenCount > 0 ? sortedTasks.slice(0, completedPreview) : sortedTasks
            const allowed = activeTask !== null && canDropOn(activeTask, column)

            return (
              <DroppableColumn
                key={column.id}
                // Telefonda bırakma hedefi üstteki aşama şerididir; açık sütun ayrı kimlikle durur.
                id={(phone ? 'panel-' : 'column-') + column.id}
                allowed={allowed && !phone}
              >
                <h2 className="task-board__heading">
                  <span className={'task-board__dot task-board__dot--' + column.kind} aria-hidden="true" />
                  <span className="task-board__title">{label}</span>
                  <span className="task-board__count">{allColumnTasks.length}</span>
                  {(phone ? column.id === columns[0]?.id : index === 0) && onCreate && (
                    <Tooltip title={t('taskUi.newTask')}>
                      <Button
                        size="small"
                        type="text"
                        icon={<PlusOutlined />}
                        aria-label={t('taskUi.newTask')}
                        disabled={disabled}
                        onClick={onCreate}
                      />
                    </Tooltip>
                  )}
                </h2>

                {columnTasks.length > 0 ? (
                  <div
                    className="task-board__cards"
                    role="group"
                    aria-label={label}
                  >
                    {columnTasks.map(task => (
                      <DraggableCard
                        key={task.id}
                        task={task}
                        enabled={canDrag(task)}
                        onOpen={() => onDetails(task.id)}
                        lockReason={disabled ? null : lockReason?.(task) ?? null}
                      >
                        {renderCard(task)}
                      </DraggableCard>
                    ))}

                    {completed && sortedTasks.length > completedPreview && (
                      <Button type="link" size="small" onClick={() => setShowAllCompleted(open => !open)}>
                        {showAllCompleted
                          ? t('taskUi.showRecentCompleted')
                          : t('taskUi.showAllCompleted', { count: hiddenCount })}
                      </Button>
                    )}
                  </div>
                ) : loading && tasks.length === 0 ? (
                  <div className="task-board__cards" aria-hidden="true">
                    {[0, 1].map(index => (
                      <div key={index} className="task-board__skeleton">
                        <Skeleton active title={{ width: '70%' }} paragraph={{ rows: 2 }} />
                      </div>
                    ))}
                  </div>
                ) : (
                  <EmptyState compact bordered title={t('taskUi.columnEmpty')} />
                )}
              </DroppableColumn>
            )
          })}
        </div>

        <DragOverlay>
          {activeTask && (
            <div className="task-board__overlay">
              {renderCard(activeTask)}
            </div>
          )}
        </DragOverlay>
      </DndContext>
    </Spin>
  )
}
