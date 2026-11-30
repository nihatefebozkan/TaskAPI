import { useEffect, useRef, useState } from 'react'
import { RollbackOutlined } from '@ant-design/icons'
import { Button, Table, Tooltip } from 'antd'
import type { TableColumnsType } from 'antd'
import { useTranslation } from 'react-i18next'
import type { TaskItem } from '../../types/task'
import { useSessionCheck } from '../../context/use-session-check'
import { formatDate } from '../../utils/date'
import { getErrorKey } from '../../utils/errors'
import { getDeletedTasks, restoreTask } from '../../utils/tasks'
import { Dialog, EmptyState, NoticeStack, UserLabel } from '../../components'
import './styles/index.css'

type DeletedTasksProps = {
  projectId: number
  /** Kapalı projede silinenler görülür ama geri alınamaz. */
  readOnly?: boolean
  onClose: () => void
  onRestored: () => void
}

export default function DeletedTasks({ projectId, readOnly = false, onClose, onRestored }: DeletedTasksProps) {
  const { t, i18n } = useTranslation()
  const sessionLost = useSessionCheck()
  const [tasks, setTasks] = useState<TaskItem[]>([])
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [successKey, setSuccessKey] = useState<string | null>(null)
  const mounted = useRef(false)

  const language = i18n.resolvedLanguage ?? 'tr'

  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    let active = true

    async function load() {
      setLoading(true)

      try {
        const result = await getDeletedTasks(projectId, controller.signal)
        if (active) setTasks(result)
      } catch (error) {
        if (!active) return

        if (sessionLost()) return

        setTasks([])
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
  }, [projectId, sessionLost])

  async function restore(id: number) {
    if (busy) return

    setBusy(true)
    setErrorKey(null)
    setSuccessKey(null)

    try {
      await restoreTask(id)
      if (!mounted.current) return

      setTasks(current => current.filter(task => task.id !== id))
      setSuccessKey('taskUi.restored')
      onRestored()
    } catch (error) {
      if (!mounted.current) return

      if (sessionLost()) return

      setErrorKey(getErrorKey(error))
    } finally {
      if (mounted.current) setBusy(false)
    }
  }

  const columns: TableColumnsType<TaskItem> = [
    { key: 'id', title: '#', dataIndex: 'id', width: 70 },
    {
      key: 'title',
      title: t('taskUi.title'),
      render: (_, task) => <span className="deleted-tasks__title">{task.title}</span>,
    },
    {
      key: 'deletedAt',
      title: t('taskUi.deletedAt'),
      render: (_, task) => task.deletedAt ? formatDate(task.deletedAt, language) : '—',
    },
    {
      key: 'deletedBy',
      title: t('taskUi.deletedBy'),
      render: (_, task) => task.deletedByUsername ? <UserLabel name={task.deletedByUsername} /> : '—',
    },
    {
      key: 'actions',
      title: t('taskUi.actions'),
      render: (_, task) => (
        <Tooltip title={readOnly ? t('taskUi.restoreClosed') : undefined}>
          <Button size="small" icon={<RollbackOutlined />} disabled={busy || readOnly} onClick={() => { void restore(task.id) }}>
            {t('taskUi.restore')}
          </Button>
        </Tooltip>
      ),
    },
  ]

  return (
    <Dialog
      open
      busy={busy}
      width={820}
      title={t('taskUi.deletedTasks')}
      description={t(readOnly ? 'taskUi.deletedHintClosed' : 'taskUi.deletedHint')}
      footer={null}
      onCancel={onClose}
    >
      <NoticeStack
        inset
        notices={[
          errorKey && { type: 'error', title: t(errorKey) },
          successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
        ]}
      />

      <Table<TaskItem>
        rowKey="id"
        size="middle"
        columns={columns}
        dataSource={tasks}
        loading={loading}
        pagination={false}
        scroll={{ x: true }}
        locale={{ emptyText: <EmptyState compact title={t('taskUi.noDeletedTasks')} /> }}
      />
    </Dialog>
  )
}
