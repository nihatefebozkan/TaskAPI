import { useEffect, useRef, useState } from 'react'
import { ArrowDownOutlined, ArrowUpOutlined, DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { App, Button, Input, Popconfirm, Tag, Tooltip } from 'antd'
import { useTranslation } from 'react-i18next'
import { EmptyState, NoticeStack } from '../../components'
import { TaskStates } from '../../types/task'
import type { TaskState } from '../../types/task'
import type { ProjectColumn, ProjectItem } from '../../types/project'
import {
  addProjectColumn, deleteProjectColumn, getProjectColumns, renameProjectColumn, reorderProjectColumns,
} from '../../utils/projects'
import { getErrorKey } from '../../utils/errors'

type ProjectColumnsProps = {
  project: ProjectItem
  /** Sütunlar değişti; pano yeniden yüklenir. */
  onChanged: () => void
}

const minColumns = 2
const maxNameLength = 50

const kindKeys: Record<TaskState, string> = {
  [TaskStates.Todo]: 'projects.columnKindStart',
  [TaskStates.InProgress]: 'projects.columnKindProgress',
  [TaskStates.Completed]: 'projects.columnKindDone',
}

const kindColors: Record<TaskState, string> = {
  [TaskStates.Todo]: 'default',
  [TaskStates.InProgress]: 'processing',
  [TaskStates.Completed]: 'success',
}

/** Proje ayarları → Pano: sütun ekle, adlandır, sırala, sil (yalnız yönetici). */
export default function ProjectColumns({ project, onChanged }: ProjectColumnsProps) {
  const { t } = useTranslation()
  const { modal } = App.useApp()
  const [columns, setColumns] = useState<ProjectColumn[]>([])
  const [names, setNames] = useState<Record<number, string>>({})
  const [newName, setNewName] = useState('')
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const mounted = useRef(true)
  const blocked = busy || project.isClosed

  useEffect(() => {
    mounted.current = true
    const controller = new AbortController()

    getProjectColumns(project.id, controller.signal)
      .then(result => {
        setColumns(result)
        setNames(Object.fromEntries(result.map(column => [column.id, column.name])))
      })
      .catch(error => { if (!controller.signal.aborted) setErrorKey(getErrorKey(error)) })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })

    return () => {
      mounted.current = false
      controller.abort()
    }
  }, [project.id])

  async function run(action: () => Promise<ProjectColumn[]>) {
    if (busy) return
    setBusy(true)
    setErrorKey(null)

    try {
      const result = await action()
      if (!mounted.current) return
      setColumns(result)
      setNames(Object.fromEntries(result.map(column => [column.id, column.name])))
      onChanged()
    } catch (error) {
      if (mounted.current) setErrorKey(getErrorKey(error))
    } finally {
      if (mounted.current) setBusy(false)
    }
  }

  function rename(column: ProjectColumn) {
    const name = (names[column.id] ?? '').trim()
    if (!name || name === column.name) {
      setNames(current => ({ ...current, [column.id]: column.name }))
      return
    }
    void run(() => renameProjectColumn(column.id, name))
  }

  // Sütunun türü yerinden gelir (ilk = başlangıç, son = tamamlandı). Sıralama görevleri tamamlanmış ya da
  // tamamlanmamış sayabileceği için etkilenen görev varsa önce onay istenir.
  function reorder(index: number, offset: number) {
    const reordered = [...columns]
    const [moved] = reordered.splice(index, 1)
    reordered.splice(index + offset, 0, moved)
    return reordered
  }

  // Onay sütunu her zaman son sütunun hemen önünde durmalı; bu düzeni bozacak ok baştan kapalıdır.
  function breaksReview(index: number, offset: number) {
    const target = index + offset
    if (target < 0 || target >= columns.length) return false
    const reordered = reorder(index, offset)
    const review = reordered.findIndex(column => column.isReview)
    return review !== -1 && review !== reordered.length - 2
  }

  function move(index: number, offset: number) {
    const reordered = reorder(index, offset)

    const kindAt = (position: number): TaskState =>
      position === 0 ? TaskStates.Todo : position === reordered.length - 1 ? TaskStates.Completed : TaskStates.InProgress
    let completing = 0
    let reopening = 0
    reordered.forEach((column, position) => {
      const next = kindAt(position)
      if (next === column.kind) return
      if (next === TaskStates.Completed) completing += column.taskCount
      else if (column.kind === TaskStates.Completed) reopening += column.taskCount
    })

    const apply = () => run(() => reorderProjectColumns(project.id, reordered.map(column => column.id)))
    if (completing === 0 && reopening === 0) {
      void apply()
      return
    }

    modal.confirm({
      title: t('projects.reorderConfirmTitle'),
      content: [
        completing > 0 && t('projects.reorderCompletes', { count: completing }),
        reopening > 0 && t('projects.reorderReopens', { count: reopening }),
      ].filter(Boolean).join(' '),
      okText: t('projects.reorderConfirm'),
      cancelText: t('taskUi.cancel'),
      onOk: () => apply(),
    })
  }

  function add() {
    const name = newName.trim()
    if (!name) return
    void run(async () => {
      const result = await addProjectColumn(project.id, name)
      if (mounted.current) setNewName('')
      return result
    })
  }

  function deleteHint(column: ProjectColumn) {
    if (column.isReview) return t('projects.columnReviewHint')
    if (columns.length <= minColumns) return t('projects.columnMinHint', { count: minColumns })
    if (column.taskCount > 0) return t('projects.columnNotEmptyHint', { count: column.taskCount })
    return null
  }

  return (
    <div className="project-columns">
      <p className="project-columns__hint">{t('projects.columnsHint')}</p>

      <NoticeStack inset notices={[errorKey && { type: 'error', title: t(errorKey) }]} />

      {!loading && columns.length === 0 ? (
        <EmptyState compact title={t('projects.columnsEmpty')} />
      ) : (
        <ol className="project-columns__list" aria-busy={loading}>
          {columns.map((column, index) => {
            const hint = deleteHint(column)
            return (
              <li key={column.id} className="project-columns__item">
                <span className="project-columns__order" aria-hidden="true">{index + 1}</span>
                <Input
                  className="project-columns__name"
                  aria-label={t('projects.columnName')}
                  value={names[column.id] ?? column.name}
                  maxLength={maxNameLength}
                  disabled={blocked}
                  onChange={event => setNames(current => ({ ...current, [column.id]: event.target.value }))}
                  onBlur={() => rename(column)}
                  onPressEnter={() => rename(column)}
                />
                {column.isReview
                  ? <Tag color="purple">{t('projects.columnKindReview')}</Tag>
                  : <Tag color={kindColors[column.kind]}>{t(kindKeys[column.kind])}</Tag>}
                <span className="project-columns__count">{t('projects.columnTaskCount', { count: column.taskCount })}</span>
                <span className="project-columns__actions">
                  <Tooltip title={breaksReview(index, -1) ? t('projects.columnReviewOrderHint') : t('projects.columnUp')}>
                    <Button
                      size="small"
                      icon={<ArrowUpOutlined />}
                      aria-label={t('projects.columnUp')}
                      disabled={blocked || index === 0 || breaksReview(index, -1)}
                      onClick={() => move(index, -1)}
                    />
                  </Tooltip>
                  <Tooltip title={breaksReview(index, 1) ? t('projects.columnReviewOrderHint') : t('projects.columnDown')}>
                    <Button
                      size="small"
                      icon={<ArrowDownOutlined />}
                      aria-label={t('projects.columnDown')}
                      disabled={blocked || index === columns.length - 1 || breaksReview(index, 1)}
                      onClick={() => move(index, 1)}
                    />
                  </Tooltip>
                  <Popconfirm
                    title={t('projects.columnDelete')}
                    description={t('projects.columnDeleteConfirm', { name: column.name })}
                    okText={t('projects.columnDelete')}
                    okButtonProps={{ danger: true }}
                    cancelText={t('taskUi.cancel')}
                    disabled={blocked || hint !== null}
                    onConfirm={() => run(() => deleteProjectColumn(column.id))}
                  >
                    <Tooltip title={hint ?? t('projects.columnDelete')}>
                      <Button
                        size="small"
                        danger
                        icon={<DeleteOutlined />}
                        aria-label={t('projects.columnDelete')}
                        disabled={blocked || hint !== null}
                      />
                    </Tooltip>
                  </Popconfirm>
                </span>
              </li>
            )
          })}
        </ol>
      )}

      <div className="project-columns__add">
        <Input
          placeholder={t('projects.columnNewPlaceholder')}
          aria-label={t('projects.columnNewPlaceholder')}
          value={newName}
          maxLength={maxNameLength}
          disabled={blocked}
          onChange={event => setNewName(event.target.value)}
          onPressEnter={add}
        />
        <Button type="primary" icon={<PlusOutlined />} disabled={blocked || !newName.trim()} onClick={add}>
          {t('projects.columnAdd')}
        </Button>
      </div>
    </div>
  )
}
