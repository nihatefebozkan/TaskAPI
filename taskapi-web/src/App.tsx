import { useEffect, useMemo } from 'react'
import { Alert, App as AntApp, Button, ConfigProvider } from 'antd'
import enUS from 'antd/locale/en_US'
import trTR from 'antd/locale/tr_TR'
import { useTranslation } from 'react-i18next'
import { useAuth } from './context/auth-context'
import AuthProvider from './context/auth-provider'
import { useCultureSync } from './context/culture-sync'
import { useThemeMode } from './context/theme-mode'
import { useThemeSync } from './context/theme-sync'
import AppRouter from './router/app-router'
import { antThemeFor } from './common/theme'
import AppHeader from './components/app-header/app-header'
import AppShell from './components/app-shell/app-shell'
import ErrorBoundary from './components/error-boundary/error-boundary'
import NoticeStack from './components/notice-stack/notice-stack'
import PageLoader from './components/page-loader/page-loader'

function AppContent() {
  const { t, i18n } = useTranslation()
  const {
    session,
    restoring,
    restoreError,
    logoutFailed,
    sessionExpired,
    retryRestore,
  } = useAuth()

  useCultureSync()
  useThemeSync()
  const { mode } = useThemeMode()
  const antTheme = useMemo(() => antThemeFor(mode), [mode])

  const language = i18n.resolvedLanguage === 'en' ? 'en' : 'tr'
  const signedIn = session !== null && !restoring && restoreError === null

  useEffect(() => {
    document.documentElement.lang = language
  }, [language])

  const loadingView = <PageLoader />

  const notices = (
    <NoticeStack
      notices={[
        logoutFailed && { type: 'error', title: t('errors.unexpected') },
        sessionExpired && { type: 'warning', title: t('errors.sessionExpired') },
      ]}
    />
  )

  let content
  if (restoring) {
    content = loadingView
  } else if (restoreError) {
    content = (
      <Alert
        type="error"
        showIcon
        title={t(restoreError)}
        action={<Button onClick={retryRestore}>{t('taskUi.refresh')}</Button>}
      />
    )
  } else {
    content = <AppRouter loadingView={loadingView} notices={notices} />
  }

  return (
    <ConfigProvider locale={language === 'tr' ? trTR : enUS} theme={antTheme}>
      {/* AntD App: kısa süreli bildirimlerin (message) temayı ve dili alması için. */}
      <AntApp>
      <ErrorBoundary>
      {signedIn ? content : (
        <AppShell header={<AppHeader />} notices={notices}>
          {content}
        </AppShell>
      )}
      </ErrorBoundary>
      </AntApp>
    </ConfigProvider>
  )
}

export default function App() {
  return (
    <AuthProvider>
      <AppContent />
    </AuthProvider>
  )
}
