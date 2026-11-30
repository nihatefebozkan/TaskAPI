import { createContext, useContext } from 'react'
import type { AppModule, MyPermissions, PermissionLevel } from '../types/role'

type PermissionsContextValue = {
  permissions: MyPermissions | null
  failed: boolean
  refresh: () => void
  can: (module: AppModule, level: PermissionLevel) => boolean
}

export const PermissionsContext = createContext<PermissionsContextValue | null>(null)

export function usePermissions() {
  const value = useContext(PermissionsContext)

  if (!value) {
    throw new Error('usePermissions must be used within PermissionsProvider.')
  }

  return value
}
