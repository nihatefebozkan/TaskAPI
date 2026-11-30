import { useEffect, useRef, useState } from 'react'
import { ProjectOutlined } from '@ant-design/icons'
import { Select, Skeleton, Spin, Switch } from 'antd'
import { useTranslation } from 'react-i18next'
import { usePermissions } from '../../context/permissions-context'
import type { ProjectItem, ProjectMember, ProjectPermission } from '../../types/project'
import { AppModules, PermissionLevels } from '../../types/role'
import { useSessionCheck } from '../../context/use-session-check'
import { getErrorKey, isForbidden } from '../../utils/errors'
import { getManagedProjects, getProjectMemberPermissions, setMemberPermissions } from '../../utils/roles'
import { EmptyState, NoticeStack, Panel, UserLabel } from '../../components'
import { projectPermissionLabels } from '../../common/permission-labels'
import './styles/index.css'

const permissionColumns = projectPermissionLabels

export default function ProjectPermissionsTab() {
  const { t } = useTranslation()
  const sessionLost = useSessionCheck()
  const { can, refresh } = usePermissions()
  const [projects, setProjects] = useState<ProjectItem[]>([])
  const [projectId, setProjectId] = useState<number | null>(null)
  const [members, setMembers] = useState<ProjectMember[]>([])
  const [drafts, setDrafts] = useState<Record<number, ProjectPermission[]>>({})
  const [loading, setLoading] = useState(true)
  const [savingUserId, setSavingUserId] = useState<number | null>(null)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [successKey, setSuccessKey] = useState<string | null>(null)
  const mounted = useRef(false)

  const canEdit = can(AppModules.Roles, PermissionLevels.Contributor)

  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    let active = true

    async function load() {
      setLoading(true)
      setErrorKey(null)

      try {
        const result = await getManagedProjects(controller.signal)
        if (!active) return

        setProjects(result)
        // Proje kendiliğinden seçilmez; kullanıcı listeden seçer.
        setProjectId(current => (current !== null && result.some(project => project.id === current) ? current : null))
      } catch (error) {
        if (!active) return

        if (sessionLost()) return

        if (isForbidden(error)) refresh()

        setProjects([])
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
  }, [sessionLost, refresh])

  useEffect(() => {
    if (projectId === null) return

    const controller = new AbortController()
    let active = true

    async function load(id: number) {
      setLoading(true)
      setErrorKey(null)

      try {
        const result = await getProjectMemberPermissions(id, controller.signal)
        if (!active) return

        setMembers(result)
        setDrafts(Object.fromEntries(result.map(member => [member.userId, member.permissions ?? []])))
      } catch (error) {
        if (!active) return

        if (sessionLost()) return

        if (isForbidden(error)) refresh()

        setMembers([])
        setErrorKey(getErrorKey(error))
      } finally {
        if (active) setLoading(false)
      }
    }

    void load(projectId)

    return () => {
      active = false
      controller.abort()
    }
  }, [projectId, sessionLost, refresh])

  // Anahtar çevrilince yetki hemen kaydedilir; hata olursa eski hâline döner.
  async function toggle(userId: number, permission: ProjectPermission, checked: boolean) {
    if (projectId === null || savingUserId !== null) return

    const previous = drafts[userId] ?? []
    const next = checked
      ? [...previous.filter(item => item !== permission), permission]
      : previous.filter(item => item !== permission)

    setDrafts(current => ({ ...current, [userId]: next }))
    setSavingUserId(userId)
    setErrorKey(null)
    setSuccessKey(null)

    try {
      const result = await setMemberPermissions(projectId, userId, next)
      if (!mounted.current) return

      setMembers(result)
      setDrafts(Object.fromEntries(result.map(member => [member.userId, member.permissions ?? []])))
      setSuccessKey('roles.permissionsSaved')
    } catch (error) {
      if (!mounted.current) return

      setDrafts(current => ({ ...current, [userId]: previous }))

      if (sessionLost()) return

      if (isForbidden(error)) refresh()

      setErrorKey(getErrorKey(error, 'errors.projectsChanged'))
    } finally {
      if (mounted.current) setSavingUserId(null)
    }
  }

  const noProjects = !loading && projects.length === 0 && !errorKey

  return (
    <Panel
      flush
      title={t('roles.memberPermissions')}
      description={t('roles.memberPermissionsHint')}
      extra={!noProjects && (
        <Select
          aria-label={t('roles.project')}
          placeholder={t('roles.selectProject')}
          className="roles__project-select"
          showSearch
          optionFilterProp="label"
          disabled={savingUserId !== null}
          value={projectId ?? undefined}
          options={projects.map(project => ({ value: project.id, label: project.name ?? '' }))}
          onChange={(value: number) => {
            setSuccessKey(null)
            setProjectId(value)
          }}
        />
      )}
    >
      <NoticeStack
        notices={[
          errorKey && { type: 'error', title: t(errorKey) },
          successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
          !canEdit && { type: 'info', title: t('roles.permissionsReadOnly') },
          noProjects && { type: 'info', title: t('roles.noManagedProjects') },
        ]}
      />

      {!noProjects && projectId === null && !loading && (
        <EmptyState
          compact
          icon={<ProjectOutlined />}
          title={t('roles.pickProjectTitle')}
          description={t('roles.pickProjectHint')}
        />
      )}

      {projectId !== null && (
        loading ? (
          <div className="roles__member-grid"><Skeleton active paragraph={{ rows: 4 }} /></div>
        ) : members.length === 0 ? (
          <EmptyState compact title={t('roles.noMembers')} />
        ) : (
          <div className="roles__member-grid">
            {members.map(member => {
              const granted = drafts[member.userId] ?? []
              const saving = savingUserId === member.userId

              return (
                <section key={member.userId} className="roles__member-card" aria-busy={saving}>
                  <header className="roles__member-head">
                    <UserLabel name={member.username} size="md" />
                    <span className="roles__member-count">
                      {saving ? <Spin size="small" /> : t('roles.grantedCount', { count: granted.length, total: permissionColumns.length })}
                    </span>
                  </header>

                  <ul className="roles__permission-list">
                    {permissionColumns.map(({ permission, label, hint }) => {
                      const id = 'perm-' + member.userId + '-' + permission
                      const checked = granted.includes(permission)
                      return (
                        <li key={permission} className={'roles__permission' + (checked ? ' roles__permission--on' : '')}>
                          <label htmlFor={id} className="roles__permission-text">
                            <span className="roles__permission-name">{t(label)}</span>
                            <span className="roles__permission-hint">{t(hint)}</span>
                          </label>
                          <Switch
                            id={id}
                            checked={checked}
                            disabled={!canEdit || savingUserId !== null}
                            onChange={value => { void toggle(member.userId, permission, value) }}
                          />
                        </li>
                      )
                    })}
                  </ul>
                </section>
              )
            })}
          </div>
        )
      )}
    </Panel>
  )
}
