import type { ReactNode } from 'react'
import { Grid } from 'antd'
import { useTranslation } from 'react-i18next'
import NotificationBell from '../notification-bell/notification-bell'
import './styles/index.css'

type PageHeaderProps = {
    title: ReactNode
    breadcrumb?: ReactNode
    description?: ReactNode
    actions?: ReactNode
}

export default function PageHeader({ title, breadcrumb, description, actions }: PageHeaderProps) {
    const { t } = useTranslation()
    // Masaüstünde zil her sayfanın sağ üstünde durur (telefonda üst şeritte).
    const desktop = Grid.useBreakpoint().lg === true

    return (
        <header className="page-header">
            <div className="page-header__text">
                {breadcrumb && (
                    <nav aria-label={t('location')} className="page-header__breadcrumb">
                        {breadcrumb}
                    </nav>
                )}

                <h1 className="page-header__title">{title}</h1>

                {description && <p className="page-header__description">{description}</p>}
            </div>

            {(actions || desktop) && (
                <div className="page-header__side">
                    {desktop && (
                        <div className="page-header__bell">
                            <NotificationBell placement="bottomRight" />
                        </div>
                    )}
                    {actions && <div className="page-header__actions">{actions}</div>}
                </div>
            )}
        </header>
    )
}