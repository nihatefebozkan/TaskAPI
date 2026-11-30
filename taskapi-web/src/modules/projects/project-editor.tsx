import { useEffect, useRef, useState } from 'react'
import { SaveOutlined } from '@ant-design/icons'
import { Button, Checkbox, Form, Input } from 'antd'
import { useTranslation } from 'react-i18next'
import { usePermissions } from '../../context/permissions-context'
import { useSessionCheck } from '../../context/use-session-check'
import type { ProjectInput, ProjectItem } from '../../types/project'
import type { TaskItem } from '../../types/task'
import { AppModules, PermissionLevels } from '../../types/role'
import { ApiError } from '../../utils/api'
import { formatDate, parseDate, toApiDate, toLocalInput } from '../../utils/date'
import { getErrorKey, isForbidden } from '../../utils/errors'
import { createProject, getProject, updateProject } from '../../utils/projects'
import { getTasks } from '../../utils/tasks'
import { DateField, Dialog, FormRow, NoticeStack } from '../../components'
import './styles/index.css'

type ProjectEditorProps = {
  /** Düzenlenecek proje; yoksa yeni proje oluşturulur. */
  projectId?: number
  /** true: pencere yerine sayfa/sekme içinde, kendi Kaydet düğmesiyle çizilir. */
  embedded?: boolean
  onSaved: (successKey: string) => void
  onCancel?: () => void
}

/** Proje oluşturma ve güncelleme formu; projeler sayfası ve proje ayarları aynı formu kullanır. */
export default function ProjectEditor({ projectId, embedded = false, onSaved, onCancel }: ProjectEditorProps) {
  const { t, i18n } = useTranslation()
  const sessionLost = useSessionCheck()
  const { can, refresh } = usePermissions()
  const [form] = Form.useForm<ProjectInput>()
  const [selected, setSelected] = useState<ProjectItem | null>(null)
  const [loading, setLoading] = useState(projectId !== undefined)
  const [busy, setBusy] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [exceedingTasks, setExceedingTasks] = useState<TaskItem[] | null>(null)
  // Formun açıldığı an: yeni başlangıç tarihi bundan önce seçilemez.
  const [openedAt] = useState(() => new Date())
  const startValue = Form.useWatch('startDate', form)
  const mounted = useRef(false)
  const running = useRef(false)

  const language = i18n.resolvedLanguage ?? 'tr'
  const canCreateShared = can(AppModules.Projects, PermissionLevels.Contributor)
  const required = [{ required: true, message: t('taskUi.required') }]
  const blocked = loading || busy

  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])

  useEffect(() => {
    if (projectId === undefined) {
      form.setFieldsValue({ isPersonal: !canCreateShared })
      return
    }

    let active = true

    getProject(projectId)
      .then(project => {
        if (!active) return
        setSelected(project)
        form.setFieldsValue({
          name: project.name ?? '',
          description: project.description ?? '',
          startDate: toLocalInput(project.startDate),
          endDate: toLocalInput(project.endDate),
          isPersonal: project.isPersonal,
        })
      })
      .catch(error => {
        if (!active || sessionLost()) return
        setErrorKey(getErrorKey(error))
      })
      .finally(() => { if (active) setLoading(false) })

    return () => { active = false }
  }, [projectId, form, canCreateShared, sessionLost])

  async function save(values: ProjectInput, adjustTasks = false) {
    if (running.current) return

    running.current = true
    setBusy(true)
    setErrorKey(null)

    const input: ProjectInput = {
      name: values.name.trim(),
      description: values.description?.trim() ?? '',
      startDate: toApiDate(values.startDate, selected?.startDate),
      endDate: toApiDate(values.endDate, selected?.endDate),
      isPersonal: values.isPersonal === true,
    }

    try {
      if (selected) {
        try {
          await updateProject(selected.id, input, adjustTasks)
        } catch (error) {
          if (error instanceof ApiError && error.code === 'TASKS_EXCEED_PROJECT_END') {
            const tasks = await getTasks(selected.id, { dueDateFrom: input.endDate })
            const endTime = new Date(input.endDate).getTime()
            if (mounted.current) {
              setExceedingTasks(tasks.filter(task => parseDate(task.dueDate).getTime() > endTime))
            }
          }

          throw error
        }
      } else {
        await createProject(input)
      }

      if (!mounted.current) return
      setExceedingTasks(null)
      onSaved(selected ? 'projects.updated' : 'projects.created')
    } catch (error) {
      if (!mounted.current || sessionLost()) return
      if (isForbidden(error)) refresh()
      setErrorKey(getErrorKey(error, 'errors.projectsChanged'))
    } finally {
      running.current = false
      if (mounted.current) setBusy(false)
    }
  }

  const body = (
    <>
      <NoticeStack
        inset
        notices={[
          errorKey && { type: 'error', title: t(errorKey) },
          exceedingTasks && exceedingTasks.length > 0 && {
            type: 'warning',
            title: t('projects.exceedingTasks'),
            description: (
              <div className="projects__exceeding">
                <ul className="projects__exceeding-list">
                  {exceedingTasks.map(task => (
                    <li key={task.id}>
                      #{task.id} {task.title} — {formatDate(task.dueDate, language)}
                    </li>
                  ))}
                </ul>

                <Button
                  size="small"
                  disabled={busy}
                  onClick={() => { void save(form.getFieldsValue(), true) }}
                >
                  {t('projects.adjustTasks')}
                </Button>
              </div>
            ),
          },
        ]}
      />

      <Form<ProjectInput>
        form={form}
        layout="vertical"
        disabled={blocked}
        onFinish={values => { void save(values) }}
      >
        <Form.Item
          name="name"
          label={t('projects.name')}
          rules={[{ required: true, whitespace: true, message: t('taskUi.required') }]}
        >
          <Input maxLength={200} />
        </Form.Item>

        <Form.Item
          name="description"
          label={t('projects.description')}
        >
          <Input.TextArea rows={3} maxLength={2000} showCount disabled={blocked} />
        </Form.Item>

        <FormRow>
          <Form.Item name="startDate" label={t('projects.startDate')} rules={required}>
            <DateField withTime min={openedAt} placeholder={t('dates.pick')} />
          </Form.Item>

          <Form.Item name="endDate" label={t('projects.endDate')} rules={required}>
            <DateField
              withTime
              defaultTime="18:00"
              min={startValue ? new Date(startValue) : openedAt}
              placeholder={t('dates.pick')}
            />
          </Form.Item>
        </FormRow>

        <Form.Item
          name="isPersonal"
          valuePropName="checked"
          extra={selected || projectId !== undefined ? t('projects.typeLocked') : t('projects.personalHint')}
        >
          <Checkbox disabled={blocked || projectId !== undefined || !canCreateShared}>
            {t('projects.personal')}
          </Checkbox>
        </Form.Item>

        {embedded && (
          <div className="project-editor__footer">
            <Button type="primary" htmlType="submit" icon={<SaveOutlined />} loading={busy} disabled={loading}>
              {t('taskUi.save')}
            </Button>
          </div>
        )}
      </Form>
    </>
  )

  if (embedded) return <div className="project-editor">{body}</div>

  return (
    <Dialog
      open
      forceRender
      busy={busy}
      title={t(projectId !== undefined ? 'projects.editProject' : 'projects.newProject')}
      description={selected?.name ?? undefined}
      okText={t('taskUi.save')}
      cancelText={t('taskUi.cancel')}
      onOk={() => form.submit()}
      onCancel={() => onCancel?.()}
    >
      {body}
    </Dialog>
  )
}
