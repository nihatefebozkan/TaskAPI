import { useEffect, useState } from 'react'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Button, Checkbox, Input, Popconfirm, Progress, Skeleton } from 'antd'
import { useTranslation } from 'react-i18next'
import type { SubTask } from '../../types/comment'
import { useAsyncAction } from '../../context/use-async-action'
import { getErrorKey } from '../../utils/errors'
import { addSubTask, deleteSubTask, getSubTasks, updateSubTask } from '../../utils/subtasks'
import NoticeStack from '../notice-stack/notice-stack'
import './styles/index.css'

type TaskSubTasksProps = {
  taskId: number
  /** Görevi düzenleyebilen (yönetici ya da atanan) ekler, işaretler, siler. */
  canEdit: boolean
  reloadKey?: number
}

/** Görev detayındaki alt görevler: ilerleme çubuğu, işaretleme, ekleme, yeniden adlandırma, silme. */
export default function TaskSubTasks({ taskId, canEdit, reloadKey = 0 }: TaskSubTasksProps) {
  const { t } = useTranslation()
  const { busy, errorKey, setErrorKey, run: runAction, mounted, sessionLost } = useAsyncAction()
  const [items, setItems] = useState<SubTask[] | null>(null)
  const [draft, setDraft] = useState('')
  const [adding, setAdding] = useState(false)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [editText, setEditText] = useState('')

  useEffect(() => {
    const controller = new AbortController()

    getSubTasks(taskId, controller.signal)
      .then(result => { if (mounted.current) setItems(result) })
      .catch(error => {
        if (controller.signal.aborted || !mounted.current || sessionLost()) return
        setItems(current => current ?? [])
        setErrorKey(getErrorKey(error))
      })

    return () => controller.abort()
  }, [taskId, reloadKey, sessionLost, mounted, setErrorKey])

  function run(action: () => Promise<SubTask[]>, after?: () => void) {
    return runAction(action, result => {
      setItems(result)
      after?.()
    })
  }

  function add() {
    const title = draft.trim()
    if (!title) return
    return run(() => addSubTask(taskId, title), () => setDraft(''))
  }

  function rename(item: SubTask) {
    const title = editText.trim()
    if (!title || title === item.title) {
      setEditingId(null)
      return
    }
    return run(() => updateSubTask(item.id, title, item.isDone), () => setEditingId(null))
  }

  const total = items?.length ?? 0
  const done = items?.filter(item => item.isDone).length ?? 0

  if (items !== null && total === 0 && !canEdit) return null

  return (
    <section className="task-subtasks">
      <div className="task-subtasks__head">
        <h3 className="task-subtasks__heading">{t('subtasks.title')}</h3>
        {canEdit && !adding && (
          <Button size="small" type="text" icon={<PlusOutlined />} disabled={busy} onClick={() => setAdding(true)}>
            {t('subtasks.add')}
          </Button>
        )}
      </div>

      <NoticeStack notices={[errorKey && { type: 'error', title: t(errorKey) }]} />

      {items === null ? (
        <Skeleton active title={false} paragraph={{ rows: 2 }} />
      ) : (
        <>
          {total > 0 && (
            <div className="task-subtasks__progress">
              <Progress
                size="small"
                percent={Math.round(done * 100 / total)}
                status={done === total ? 'success' : 'normal'}
                aria-label={t('subtasks.title')}
              />
              <span>{t('subtasks.progress', { done, total })}</span>
            </div>
          )}

          {total > 0 && (
            <ul className="task-subtasks__list">
              {items.map(item => (
                <li key={item.id} className={'task-subtasks__item' + (item.isDone ? ' task-subtasks__item--done' : '')}>
                  <Checkbox
                    checked={item.isDone}
                    disabled={!canEdit || busy}
                    aria-label={item.title}
                    onChange={event => { void run(() => updateSubTask(item.id, item.title, event.target.checked)) }}
                  />

                  {editingId === item.id ? (
                    <Input
                      size="small"
                      autoFocus
                      maxLength={200}
                      value={editText}
                      disabled={busy}
                      aria-label={t('subtasks.rename')}
                      onChange={event => setEditText(event.target.value)}
                      onPressEnter={() => { void rename(item) }}
                      onBlur={() => { void rename(item) }}
                      onKeyDown={event => { if (event.key === 'Escape') setEditingId(null) }}
                    />
                  ) : canEdit ? (
                    <button
                      type="button"
                      className="task-subtasks__title"
                      title={t('subtasks.rename')}
                      disabled={busy}
                      onClick={() => {
                        setEditText(item.title)
                        setEditingId(item.id)
                      }}
                    >
                      {item.title}
                    </button>
                  ) : (
                    <span className="task-subtasks__title">{item.title}</span>
                  )}

                  {canEdit && editingId !== item.id && (
                    <Popconfirm
                      title={t('subtasks.confirmDelete')}
                      okText={t('taskUi.delete')}
                      okButtonProps={{ danger: true }}
                      cancelText={t('taskUi.cancel')}
                      disabled={busy}
                      onConfirm={() => { void run(() => deleteSubTask(item.id)) }}
                    >
                      <Button
                        size="small"
                        type="text"
                        danger
                        icon={<DeleteOutlined />}
                        aria-label={t('taskUi.delete')}
                        disabled={busy}
                        className="task-subtasks__delete"
                      />
                    </Popconfirm>
                  )}
                </li>
              ))}
            </ul>
          )}

          {total === 0 && !adding && <p className="task-subtasks__empty">{t('subtasks.empty')}</p>}

          {canEdit && adding && (
            <div className="task-subtasks__add">
              <Input
                size="small"
                autoFocus
                maxLength={200}
                value={draft}
                placeholder={t('subtasks.placeholder')}
                aria-label={t('subtasks.placeholder')}
                disabled={busy}
                onChange={event => setDraft(event.target.value)}
                onPressEnter={() => { void add() }}
                onKeyDown={event => { if (event.key === 'Escape') setAdding(false) }}
              />
              <Button size="small" disabled={busy} onClick={() => { setAdding(false); setDraft('') }}>
                {t('taskUi.cancel')}
              </Button>
              <Button size="small" type="primary" disabled={busy || !draft.trim()} onClick={() => { void add() }}>
                {t('subtasks.add')}
              </Button>
            </div>
          )}
        </>
      )}
    </section>
  )
}
