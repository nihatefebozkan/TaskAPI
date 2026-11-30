import { Suspense } from 'react'
import type { ReactNode } from 'react'
import { Alert, Button } from 'antd'
import { useTranslation } from 'react-i18next'
import { BrowserRouter, Navigate, Route, Routes, useLocation } from 'react-router'
import AppShell from '../components/app-shell/app-shell'
import AppSidebar from '../components/app-sidebar/app-sidebar'
import ErrorBoundary from '../components/error-boundary/error-boundary'
import KeyboardShortcuts from '../components/keyboard-shortcuts/keyboard-shortcuts'
import { useAuth } from '../context/auth-context'
import { usePermissions } from '../context/permissions-context'
import PermissionsProvider from '../context/permissions-provider'
import NotificationsProvider from '../context/notifications-provider'
import { AuthPage, DashboardPage, NotFoundPage, ProfilePage, ProjectsPage, RolesPage, TasksPage, UsersPage, AdminTasksPage } from '../modules'
import { AppModules, PermissionLevels } from '../types/role'
import type { MyPermissions } from '../types/role'

type GuardProps = {
  loadingView: ReactNode
  allow: (permissions: MyPermissions) => boolean
  children: ReactNode
}

function PermissionGuard({ loadingView, allow, children }: GuardProps) {
  const { t } = useTranslation()
  const { permissions, failed, refresh } = usePermissions()

  if (!permissions) {
    return failed ? (
      <Alert
        type="error"
        showIcon
        title={t('errors.unexpected')}
        action={<Button onClick={refresh}>{t('taskUi.refresh')}</Button>}
      />
    ) : loadingView
  }

  return allow(permissions) ? children : <NotFoundPage kind="forbidden" />
}

/** Sayfa çökerse yalnızca içerik alanı hata ekranı gösterir; adres değişince sıfırlanır. */
function PageBoundary({ children }: { children: ReactNode }) {
  const { pathname } = useLocation()
  return <ErrorBoundary resetKey={pathname}>{children}</ErrorBoundary>
}

type AppRouterProps = {
  loadingView: ReactNode
  notices?: ReactNode
}

export default function AppRouter({ loadingView, notices }: AppRouterProps) {
  const { session, loggingOut, handleAuthenticated, handleSessionExpired } = useAuth()

  function page(element: ReactNode) {
    if (!session) return <Navigate to="/login" replace />
    if (loggingOut) return loadingView

    return (
      <AppShell
        notices={notices}
        sidebar={<AppSidebar />}
      >
        <PageBoundary>
          <Suspense fallback={loadingView}>{element}</Suspense>
        </PageBoundary>
        <KeyboardShortcuts />
      </AppShell>
    )
  }

  return (
    <BrowserRouter>
      <PermissionsProvider>
      <NotificationsProvider>
        <Routes>
          <Route
            path="/login"
            element={
              session
                ? <Navigate to="/dashboard" replace />
                : <AuthPage onAuthenticated={handleAuthenticated} />
            }
          />
          <Route path="/dashboard" element={page(<DashboardPage />)} />
          <Route path="/projects" element={page(<ProjectsPage />)} />
          <Route path="/profile" element={page(<ProfilePage />)} />
          <Route
            path="/projects/:projectId"
            element={page(<TasksPage onSessionExpired={handleSessionExpired} />)}
          />
          <Route
            path="/users"
            element={page(
              <PermissionGuard
                loadingView={loadingView}
                allow={permissions =>
                  permissions.permissions.some(item =>
                    item.module === AppModules.Users &&
                    item.level >= PermissionLevels.View)}
              >
                <UsersPage />
              </PermissionGuard>,
            )}
          />
          <Route
            path="/tasks"
            element={page(
              <PermissionGuard loadingView={loadingView} allow={permissions => permissions.isAdmin}>
                <AdminTasksPage />
              </PermissionGuard>,
            )}
          />
          <Route
            path="/roles"
            element={page(
              <PermissionGuard
                loadingView={loadingView}
                allow={permissions =>
                  permissions.isAdmin ||
                  permissions.permissions.some(item =>
                    item.module === AppModules.Roles &&
                    item.level >= PermissionLevels.View)}
              >
                <RolesPage />
              </PermissionGuard>,
            )}
          />
          <Route
            path="/"
            element={<Navigate to={session ? '/dashboard' : '/login'} replace />}
          />
          <Route
            path="*"
            element={session ? page(<NotFoundPage />) : <Navigate to="/login" replace />}
          />
        </Routes>
      </NotificationsProvider>
      </PermissionsProvider>
    </BrowserRouter>
  )
}
