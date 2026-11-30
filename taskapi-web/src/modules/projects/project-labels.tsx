import { useEffect, useState } from 'react'
import { CheckOutlined, DeleteOutlined, EditOutlined, PlusOutlined } from '@ant-design/icons'
import { Button, Input, Popconfirm, Table, Tag } from 'antd'
import type { TableColumnsType } from 'antd'
import { useTranslation } from 'react-i18next'
import type { ProjectItem } from '../../types/project'
import type { ProjectLabel } from '../../types/comment'
import { useAsyncAction } from '../../context/use-async-action'
import { getErrorKey } from '../../utils/errors'
import { addLabel, deleteLabel, getLabels, labelColors, updateLabel } from '../../utils/labels'
import { NoticeStack } from '../../components'
import './styles/index.css'

type ProjectLabelsProps = {
  project: ProjectItem
  onChanged: () => void
}

type Draft = { id: number | null; name: string; color: string }

/** Renk seçici: hazır renkler arasından tek seçim. */
function ColorPicker({ value, disabled, onChange }: { value: string; disabled: boolean; onChange: (color: string) => void }) {
  const { t } = useTranslation()

  return (
    <span className="project-labels__colors" role="radiogroup" aria-label={t('labels.color')}>
      {labelColors.map(color => (
        <button
          key={color}
          type="button"
          role="radio"
          aria-checked={value === color}
          aria-label={color}
          disabled={disabled}
          className={'project-labels__color' + (value === color ? ' project-labels__color--active' : '')}
          style={{ background: color }}
          onClick={() => onChange(color)}
        >
          {value === color && <CheckOutlined />}
        </button>
      ))}
    </span>
  )
}

/** Proje ayarları → Etiketler: yönetici etiket ekler, adını/rengini değiştirir, siler. */
export default function ProjectLabels({ project, onChanged }: ProjectLabelsProps) {
  const { t } = useTranslation()
  const { busy, errorKey, setErrorKey, run: runAction, mounted, sessionLost } = useAsyncAction('errors.projectsChanged')
  const [labels, setLabels] = useState<ProjectLabel[]>([])
  const [loading, setLoading] = useState(true)
  const [draft, setDraft] = useState<Draft>({ id: null, name: '', color: labelColors[0] })
  const [editing, setEditing] = useState<Draft | null>(null)

  const readOnly = project.isClosed
  const blocked = loading || busy || readOnly

  useEffect(() => {
    const controller = new AbortController()

    getLabels(project.id, controller.signal)
      .then(result => { if (mounted.current) setLabels(result) })
      .catch(error => {
        if (controller.signal.aborted || !mounted.current || sessionLost()) return
        setErrorKey(getErrorKey(error))
      })
      .finally(() => { if (!controller.signal.aborted && mounted.current) setLoading(false) })

    return () => controller.abort()
  }, [project.id, sessionLost, mounted, setErrorKey])

  function run(action: () => Promise<ProjectLabel[]>, after?: () => void) {
    return runAction(action, result => {
      setLabels(result)
      after?.()
      onChanged()
    })
  }

  function create() {
    const name = draft.name.trim()
    if (!name) return
    return run(() => addLabel(project.id, name, draft.color), () => setDraft({ id: null, name: '', color: draft.color }))
  }

  function save() {
    if (!editing || editing.id === null || !editing.name.trim()) return
    const { id, name, color } = editing
    return run(() => updateLabel(id as number, name.trim(), color), () => setEditing(null))
  }

  const columns: TableColumnsType<ProjectLabel> = [
    {
      key: 'name',
      title: t('labels.name'),
      render: (_, label) => editing?.id === label.id ? (
        <div className="project-labels__edit">
          <Input
            size="small"
            maxLength={30}
            value={editing.name}
            aria-label={t('labels.name')}
            disabled={busy}
            onChange={event => setEditing({ ...editing, name: event.target.value })}
            onPressEnter={() => { void save() }}
          />
          <ColorPicker value={editing.color} disabled={busy} onChange={color => setEditing({ ...editing, color })} />
        </div>
      ) : (
        <Tag color={label.color}>{label.name}</Tag>
      ),
    },
    {
      key: 'taskCount',
      title: t('labels.taskCount'),
      width: 110,
      render: (_, label) => label.taskCount,
    },
    ...(readOnly ? [] : [{
      key: 'actions',
      title: t('taskUi.actions'),
      width: 190,
      render: (_: unknown, label: ProjectLabel) => editing?.id === label.id ? (
        <span className="project-labels__actions">
          <Button size="small" disabled={busy} onClick={() => setEditing(null)}>{t('taskUi.cancel')}</Button>
          <Button size="small" type="primary" disabled={busy || !editing.name.trim()} onClick={() => { void save() }}>
            {t('taskUi.save')}
          </Button>
        </span>
      ) : (
        <span className="project-labels__actions">
          <Button
            size="small"
            icon={<EditOutlined />}
            aria-label={t('taskUi.edit')}
            disabled={blocked}
            onClick={() => setEditing({ id: label.id, name: label.name, color: label.color })}
          />
          <Popconfirm
            title={t('labels.confirmDelete', { name: label.name })}
            description={label.taskCount > 0 ? t('labels.deleteHint', { count: label.taskCount }) : undefined}
            okText={t('taskUi.delete')}
            okButtonProps={{ danger: true }}
            cancelText={t('taskUi.cancel')}
            disabled={blocked}
            onConfirm={() => { void run(() => deleteLabel(label.id)) }}
          >
            <Button size="small" danger icon={<DeleteOutlined />} aria-label={t('taskUi.delete')} disabled={blocked} />
          </Popconfirm>
        </span>
      ),
    }]),
  ]

  return (
    <div className="project-labels">
      <NoticeStack inset notices={[errorKey && { type: 'error', title: t(errorKey) }]} />

      <p className="project-labels__hint">{t('labels.hint')}</p>

      {!readOnly && (
        <div className="project-labels__add">
          <Input
            maxLength={30}
            value={draft.name}
            placeholder={t('labels.newName')}
            aria-label={t('labels.newName')}
            disabled={blocked}
            className="project-labels__name"
            onChange={event => setDraft({ ...draft, name: event.target.value })}
            onPressEnter={() => { void create() }}
          />
          <ColorPicker value={draft.color} disabled={blocked} onChange={color => setDraft({ ...draft, color })} />
          <Button type="primary" icon={<PlusOutlined />} disabled={blocked || !draft.name.trim()} onClick={() => { void create() }}>
            {t('labels.add')}
          </Button>
        </div>
      )}

      <Table<ProjectLabel>
        rowKey="id"
        size="middle"
        columns={columns}
        dataSource={labels}
        loading={loading}
        pagination={false}
        locale={{ emptyText: t('labels.empty') }}
      />
    </div>
  )
}
