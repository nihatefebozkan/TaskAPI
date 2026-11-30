import { useCallback, useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import type { LoginResponse } from '../types/auth'
import { ApiError } from '../utils/api'
import { getSession, logout, restoreSession } from '../utils/auth'
import { AuthContext } from './auth-context'

export default function AuthProvider({ children }: { children: ReactNode }) {
    const [session, setSession] = useState<LoginResponse | null>(null)
    const [restoring, setRestoring] = useState(true)
    const [restoreError, setRestoreError] = useState<string | null>(null)
    const [restoreAttempt, setRestoreAttempt] = useState(0)
    const [loggingOut, setLoggingOut] = useState(false)
    const [logoutFailed, setLogoutFailed] = useState(false)
    const [sessionExpired, setSessionExpired] = useState(false)

    useEffect(() => {
        let active = true

        async function restore() {
            try {
                await restoreSession()

                if (active) {
                    setSession(getSession())
                }
            } catch (error) {
                if (active) {
                    setSession(null)
                    setRestoreError(
                        error instanceof ApiError && error.status === 0
                            ? 'errors.network'
                            : 'errors.unexpected',
                    )
                }
            } finally {
                if (active) {
                    setRestoring(false)
                }
            }
        }

        void restore()

        return () => {
            active = false
        }
    }, [restoreAttempt])

    function retryRestore() {
        setRestoreError(null)
        setRestoring(true)
        setRestoreAttempt(current => current + 1)
    }

    const handleAuthenticated = useCallback(() => {
        setLogoutFailed(false)
        setSessionExpired(false)
        setSession(getSession())
    }, [])

    const handleSessionExpired = useCallback(() => {
        setLogoutFailed(false)
        setSessionExpired(true)
        setSession(null)
    }, [])

    async function handleLogout() {
        setLoggingOut(true)
        setLogoutFailed(false)
        setSessionExpired(false)

        try {
            await logout()
        } catch {
            setLogoutFailed(true)
        } finally {
            setSession(getSession())
            setLoggingOut(false)
        }
    }

    return (
        <AuthContext.Provider
            value={{
                session,
                restoring,
                restoreError,
                loggingOut,
                logoutFailed,
                sessionExpired,
                retryRestore,
                handleAuthenticated,
                handleSessionExpired,
                handleLogout,
            }}
        >
            {children}
        </AuthContext.Provider>
    )
}