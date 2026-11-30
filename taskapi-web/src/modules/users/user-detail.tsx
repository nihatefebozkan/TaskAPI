import { useEffect, useRef, useState } from 'react'
import { CalendarOutlined, EditOutlined, FolderOutlined, SafetyOutlined } from '@ant-design/icons'
import { Button, Drawer, Select, Skeleton, Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import { usePermissions } from '../../context/permissions-context'
import { roleLabel } from '../../common/role-labels'
import { AdminRoleId } from '../../types/role'
import type { RoleItem } from '../../types/role'
import type { UserItem } from '../../types/user'
import { useSessionCheck } from '../../context/use-session-check'
import { formatDate } from '../../utils/date'
import { getErrorKey, isForbidden } from '../../utils/errors'
import { getRoles, setUserRoles } from '../../utils/roles'
import { getUserProjects } from '../../utils/projects'
import type { UserProject } from '../../types/project'
import { projectPermissionLabels } from '../../common/permission-labels'
import { EmptyState, NoticeStack, TagList, UserAvatar } from '../../components'
import './styles/index.css'

type UserDetailProps = {
  user: UserItem
  onClose: () => void
  onChanged: () => void
}

/** Kullanıcılar ekranında satıra tıklayınca açılan yan panel: kimlik, roller ve kayıtlı olduğu projeler. */
export default function UserDetail({ user, onClose, onChanged }: UserDetailProps) {
  const { t, i18n } = useTranslation()
  const sessionLost = useSessionCheck()
  const { permissions, refresh } = usePermissions()
  const [roles, setRoles] = useState<RoleItem[]>([])
  const [editing, setEditing] = useState(false)
  const [roleIds, setRoleIds] = useState<number[]>([])
  const [busy, setBusy] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [successKey, setSuccessKey] = useState<string | null>(null)
  const mounted = useRef(true)

  const language = i18n.resolvedLanguage ?? 'tr'
  const isAdmin = permissions?.isAdmin === true
  const isMainAdmin = permissions?.isMainAdmin === true
  // Ana adminin rollerini yalnız ana admin değiştirebilir.
  const canEditRoles = isAdmin && (!user.isMainAdmin || isMainAdmin)
  const [projects, setProjects] = useState<UserProject[] | null>(null)
  const [projectsFailed, setProjectsFailed] = useState(false)
  const userRoles = user.roles.filter(role => role.id !== AdminRoleId)

  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])

  // Rol listesi yalnız düzenleme yetkisi olana gerekir.
  useEffect(() => {
    if (!canEditRoles) return

    const controller = new AbortController()
    getRoles(controller.signal)
      .then(result => setRoles(result))
      .catch(() => undefined)

    return () => controller.abort()
  }, [canEditRoles])

  // Kayıtlı olduğu projeler ve yetkileri: tek istek (sunucu yöneticiliği ve eklenme tarihini de verir).
  useEffect(() => {
    const controller = new AbortController()
    let active = true

    async function load() {
      setProjects(null)
      setProjectsFailed(false)

      try {
        const result = await getUserProjects(user.id, controller.signal)

        if (!active) return
        setProjects([...result].sort((left, right) =>
          Number(right.isManager) - Number(left.isManager) || left.name.localeCompare(right.name, language)))
      } catch {
        if (!active || sessionLost()) return
        setProjects([])
        setProjectsFailed(true)
      }
    }

    void load()

    return () => {
      active = false
      controller.abort()
    }
  }, [user.id, language, sessionLost])

  async function run(action: () => Promise<void>, conflictKey: string) {
    setBusy(true)
    setErrorKey(null)
    setSuccessKey(null)

    try {
      await action()
    } catch (error) {
      if (!mounted.current) return

      if (sessionLost()) return

      if (isForbidden(error)) refresh()
      setErrorKey(getErrorKey(error, conflictKey))
    } finally {
      if (mounted.current) setBusy(false)
    }
  }

  function startEditing() {
    setRoleIds(userRoles.map(role => role.id))
    setErrorKey(null)
    setSuccessKey(null)
    setEditing(true)
  }

  function saveRoles() {
    return run(async () => {
      await setUserRoles(user.id, roleIds)
      if (!mounted.current) return

      setEditing(false)
      setSuccessKey('roles.userRolesSaved')
      refresh()
      onChanged()
    }, 'errors.userRolesChanged')
  }

  return (
    <Drawer
      open
      size={420}
      title={t('users.detailTitle')}
      rootClassName="user-detail"
      maskClosable={!busy}
      keyboard={!busy}
      onClose={() => { if (!busy) onClose() }}
    >
      <div className="user-detail__identity">
        <UserAvatar name={user.username} size="lg" />
        <div className="user-detail__name-block">
          <strong className="user-detail__name">{user.username}</strong>
          <span className="user-detail__badges">
            {user.isMainAdmin && <Tag color="gold">{t('users.mainAdmin')}</Tag>}
            {!user.isMainAdmin && user.isAdmin && <Tag color="blue">{t('users.admin')}</Tag>}
          </span>
        </div>
      </div>

      <p className="user-detail__meta">
        <CalendarOutlined aria-hidden="true" />
        {t('users.createdAt')}: {formatDate(user.createdAt, language)}
      </p>

      <NoticeStack
        notices={[
          errorKey && { type: 'error', title: t(errorKey) },
          successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
        ]}
      />

      <section className="user-detail__section">
        <div className="user-detail__section-head">
          <h3 className="user-detail__heading"><SafetyOutlined aria-hidden="true" /> {t('users.roles')}</h3>
          {canEditRoles && !editing && (
            <Button size="small" icon={<EditOutlined />} disabled={busy} onClick={startEditing}>
              {t('roles.editUserRoles')}
            </Button>
          )}
        </div>

        {editing ? (
          <div className="user-detail__editor">
            <Select
              mode="multiple"
              allowClear
              aria-label={t('users.roles')}
              className="user-detail__select"
              disabled={busy}
              value={roleIds}
              onChange={setRoleIds}
              options={roles
                .filter(role => role.id !== AdminRoleId)
                .map(role => ({ value: role.id, label: roleLabel(role.name, t) }))}
            />
            <p className="user-detail__hint">{t('roles.userRolesHint')}</p>
            <div className="user-detail__editor-actions">
              <Button disabled={busy} onClick={() => setEditing(false)}>{t('taskUi.cancel')}</Button>
              <Button type="primary" loading={busy} onClick={() => { void saveRoles() }}>
                {t('taskUi.save')}
              </Button>
            </div>
          </div>
        ) : (
          <TagList
            items={userRoles.map(role => ({ key: role.id, label: roleLabel(role.name, t) }))}
            emptyText={t('users.noRoles')}
          />
        )}
      </section>

      <section className="user-detail__section">
        <div className="user-detail__section-head">
          <h3 className="user-detail__heading"><FolderOutlined aria-hidden="true" /> {t('users.projects')}</h3>
          {projects && projects.length > 0 && <span className="user-detail__count">{projects.length}</span>}
        </div>

        {projects === null ? (
          <Skeleton active title={false} paragraph={{ rows: 3 }} />
        ) : projectsFailed ? (
          <EmptyState compact title={t('errors.unexpected')} />
        ) : projects.length === 0 ? (
          <EmptyState compact icon={<FolderOutlined />} title={t('users.noProjects')} />
        ) : (
          <ul className="user-detail__projects">
            {projects.map(project => (
              <li key={project.projectId} className={'user-detail__project' + (project.isClosed ? ' user-detail__project--closed' : '')}>
                <div className="user-detail__project-head">
                  <span className="user-detail__project-name">{project.name}</span>
                  <Tag color={project.isManager ? 'blue' : undefined}>
                    {t(project.isManager ? 'users.projectManager' : 'users.projectMember')}
                  </Tag>
                </div>
                <span className="user-detail__project-meta">
                  {[
                    project.addedAt && t('users.projectAddedAt', { date: formatDate(project.addedAt, language) }),
                    project.isPersonal && t('users.personalProject'),
                    project.isClosed && t('users.closedProject'),
                  ].filter(Boolean).join(' · ')}
                </span>
                {!project.isManager && (
                  <TagList
                    items={projectPermissionLabels
                      .filter(item => project.permissions.includes(item.permission))
                      .map(item => ({ key: item.permission, label: t(item.label) }))}
                    emptyText={t('users.noProjectPermissions')}
                  />
                )}
              </li>
            ))}
          </ul>
        )}
      </section>
    </Drawer>
  )
}
