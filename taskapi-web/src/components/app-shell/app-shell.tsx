import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import './styles/index.css'

type AppShellProps = {
  header?: ReactNode
  sidebar?: ReactNode
  notices?: ReactNode
  children: ReactNode
}

export default function AppShell({ header, sidebar, notices, children }: AppShellProps) {
  const { t } = useTranslation()
  const variant = sidebar ? 'app-shell--with-sidebar' : 'app-shell--public'

  return (
    <div className={'app-shell ' + variant}>
      <a className="app-shell__skip" href="#main-content">{t('skipToContent')}</a>
      {header}
      {sidebar}
      <main id="main-content" tabIndex={-1} className="app-shell__content">
        {notices && <div className="app-shell__notices">{notices}</div>}
        {children}
      </main>
    </div>
  )
}
