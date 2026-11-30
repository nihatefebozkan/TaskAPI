import { createContext, useContext } from 'react'
import type { LoginResponse } from '../types/auth'

type AuthContextValue = {
    session: LoginResponse | null
    restoring: boolean
    restoreError: string | null
    loggingOut: boolean
    logoutFailed: boolean
    sessionExpired: boolean
    retryRestore: () => void
    handleAuthenticated: () => void
    handleSessionExpired: () => void
    handleLogout: () => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth() {
    const auth = useContext(AuthContext)

    if (!auth) {
        throw new Error('useAuth must be used within AuthProvider.')
    }

    return auth
}