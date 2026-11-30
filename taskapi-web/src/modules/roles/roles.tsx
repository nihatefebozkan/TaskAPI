import { useCallback, useEffect, useState } from 'react'
import { Tabs } from 'antd'
import { useTranslation } from 'react-i18next'
import { usePermissions } from '../../context/permissions-context'
import { AppModules, PermissionLevels } from '../../types/role'
import type { RoleItem } from '../../types/role'
import { useSessionCheck } from '../../context/use-session-check'
import { getErrorKey, isForbidden } from '../../utils/errors'
import { getRoles } from '../../utils/roles'
import ProjectPermissionsTab from './project-permissions'
import SystemRoles from './system-roles'
import { NoticeStack, Page } from '../../components'
import './styles/index.css'

export default function RolesPage() {
  const { t } = useTranslation()
  const sessionLost = useSessionCheck()
  const { permissions, can, refresh } = usePermissions()
  const [roles, setRoles] = useState<RoleItem[]>([])
  const [loading, setLoading] = useState(true)
  const [reload, setReload] = useState(0)
  const [errorKey, setErrorKey] = useState<string | null>(null)

  const isAdmin = permissions?.isAdmin === true
  const canViewProjects = can(AppModules.Roles, PermissionLevels.View)

  useEffect(() => {
    if (!isAdmin) return

    const controller = new AbortController()
    let active = true

    async function load() {
      setLoading(true)
      setErrorKey(null)

      try {
        const result = await getRoles(controller.signal)
        if (active) setRoles(result)
      } catch (error) {
        if (!active) return

        if (sessionLost()) return

        if (isForbidden(error)) refresh()

        setRoles([])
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
  }, [isAdmin, reload, sessionLost, refresh])

  const reloadRoles = useCallback(() => {
    setReload(current => current + 1)
  }, [])

  return (
    <Page title={t('roles.title')}>
      <Tabs
        items={[
          ...(isAdmin ? [{
            key: 'system',
            label: t('roles.systemTab'),
            children: (
              <div className="roles__stack">
                <NoticeStack notices={[errorKey && { type: 'error', title: t(errorKey) }]} />

                <SystemRoles roles={roles} loading={loading} onChanged={reloadRoles} />
              </div>
            ),
          }] : []),
          ...(canViewProjects ? [{
            key: 'projects',
            label: t('roles.projectsTab'),
            children: <ProjectPermissionsTab />,
          }] : []),
        ]}
      />
    </Page>
  )
}
