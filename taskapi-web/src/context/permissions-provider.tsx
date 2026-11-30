import { useCallback, useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import { useLocation } from 'react-router'
import type { AppModule, MyPermissions, PermissionLevel } from '../types/role'
import { getSession } from '../utils/auth'
import { getMyPermissions } from '../utils/roles'
import { useAuth } from './auth-context'
import { PermissionsContext } from './permissions-context'

export default function PermissionsProvider({ children }: { children: ReactNode }) {
  const { session, handleSessionExpired } = useAuth()
  const { pathname } = useLocation()
  const [permissions, setPermissions] = useState<MyPermissions | null>(null)
  const [failed, setFailed] = useState(false)
  const [reload, setReload] = useState(0)
  const hasSession = session !== null
  const [previousHasSession, setPreviousHasSession] = useState(hasSession)

  if (previousHasSession !== hasSession) {
    setPreviousHasSession(hasSession)
    setPermissions(null)
    setFailed(false)
  }

  useEffect(() => {
    if (!hasSession) return

    const controller = new AbortController()
    let active = true

    async function load() {
      try {
        const result = await getMyPermissions(controller.signal)
        if (!active) return

        setPermissions(result)
        setFailed(false)
      } catch {
        if (!active) return

        if (!getSession()) {
          handleSessionExpired()
          return
        }

        setFailed(true)
      }
    }

    void load()

    return () => {
      active = false
      controller.abort()
    }
  }, [hasSession, pathname, reload, handleSessionExpired])

  const refresh = useCallback(() => {
    setReload(current => current + 1)
  }, [])

  const can = useCallback(
    (module: AppModule, level: PermissionLevel) =>
      (permissions?.permissions.find(item => item.module === module)?.level ?? 0) >= level,
    [permissions],
  )

  return (
    <PermissionsContext.Provider value={{ permissions, failed, refresh, can }}>
      {children}
    </PermissionsContext.Provider>
  )
}
