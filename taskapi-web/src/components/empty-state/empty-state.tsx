import type { ReactNode } from 'react'
import { InboxOutlined } from '@ant-design/icons'
import './styles/index.css'

type EmptyStateProps = {
  title: ReactNode
  description?: ReactNode
  icon?: ReactNode
  action?: ReactNode
  /** Sütun, tablo ya da açılır kutu içinde daha küçük boşluklar. */
  compact?: boolean
  /** Sayfa gövdesinde tek başına durduğunda kesikli çerçeve çizer. */
  bordered?: boolean
}

export default function EmptyState({
  title, description, icon = <InboxOutlined />, action, compact = false, bordered = false,
}: EmptyStateProps) {
  return (
    <div
      className={
        'empty-state' +
        (compact ? ' empty-state--compact' : '') +
        (bordered ? ' empty-state--bordered' : '')
      }
    >
      <span className="empty-state__icon" aria-hidden="true">{icon}</span>
      <p className="empty-state__title">{title}</p>
      {description && <p className="empty-state__description">{description}</p>}
      {action && <div className="empty-state__action">{action}</div>}
    </div>
  )
}
