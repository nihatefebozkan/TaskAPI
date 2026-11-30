import { useState } from 'react'
import { BellOutlined } from '@ant-design/icons'
import { Badge, Button, Drawer, Popover, Skeleton } from 'antd'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { useNotifications } from '../../context/notifications-context'
import { notificationLink, notificationText } from '../../common/notification-text'
import type { NotificationItem } from '../../types/notification'
import { parseDate } from '../../utils/date'
import EmptyState from '../empty-state/empty-state'
import './styles/index.css'

function relativeTime(value: string, language: string) {
  const seconds = Math.round((parseDate(value).getTime() - Date.now()) / 1000)
  const format = new Intl.RelativeTimeFormat(language, { numeric: 'auto' })
  const steps: [Intl.RelativeTimeFormatUnit, number][] = [['day', 86400], ['hour', 3600], ['minute', 60]]
  for (const [unit, size] of steps) {
    if (Math.abs(seconds) >= size) return format.format(Math.round(seconds / size), unit)
  }
  return format.format(0, 'minute')
}

type NotificationBellProps = {
  /** Telefonda liste yandaki baloncuk yerine üstten açılan tam genişlik bir menüde gösterilir. */
  sheet?: boolean
  /** Masaüstünde baloncuğun açılacağı yön. */
  placement?: 'rightTop' | 'bottomRight'
}

/** Kenar menüdeki zil: okunmamış sayısı ve son bildirimler. */
export default function NotificationBell({ sheet = false, placement = 'bottomRight' }: NotificationBellProps) {
  const { t, i18n } = useTranslation()
  const navigate = useNavigate()
  const context = useNotifications()
  const [open, setOpen] = useState(false)
  const language = i18n.resolvedLanguage ?? 'tr'

  if (!context) return null
  const { items, unreadCount, loading, markRead, markAllRead } = context

  function select(item: NotificationItem) {
    if (!item.isRead) markRead(item.id)
    setOpen(false)
    void navigate(notificationLink(item))
  }

  const content = (
    <div className="notification-bell__panel">
      <div className="notification-bell__head">
        <strong>{t('notifications.title')}</strong>
        <Button type="link" size="small" disabled={unreadCount === 0} onClick={markAllRead}>
          {t('notifications.markAll')}
        </Button>
      </div>

      {loading && items.length === 0 ? (
        <Skeleton active paragraph={{ rows: 3 }} />
      ) : items.length === 0 ? (
        <EmptyState compact title={t('notifications.empty')} />
      ) : (
        <ul className="notification-bell__list">
          {items.map(item => {
            const text = notificationText(item, t)
            return (
              <li key={item.id}>
                <button
                  type="button"
                  className={'notification-bell__item' + (item.isRead ? '' : ' notification-bell__item--unread')}
                  onClick={() => select(item)}
                >
                  <strong className="notification-bell__project">{text.title}</strong>
                  <span className="notification-bell__body">{text.body}</span>
                  <time className="notification-bell__time" dateTime={item.createdAt}>
                    {relativeTime(item.createdAt, language)}
                  </time>
                </button>
              </li>
            )
          })}
        </ul>
      )}
    </div>
  )

  const trigger = (
    <Badge count={unreadCount} size="small" overflowCount={99}>
      <Button
        type="text"
        icon={<BellOutlined />}
        aria-label={t('notifications.title') + (unreadCount ? ` (${unreadCount})` : '')}
        aria-expanded={open}
        onClick={sheet ? () => setOpen(current => !current) : undefined}
      />
    </Badge>
  )

  if (sheet) {
    return (
      <>
        {trigger}
        <Drawer
          open={open}
          placement="top"
          closable={false}
          rootClassName="notification-bell__sheet"
          onClose={() => setOpen(false)}
        >
          {content}
        </Drawer>
      </>
    )
  }

  return (
    <Popover
      open={open}
      onOpenChange={setOpen}
      trigger="click"
      placement={placement}
      content={content}
      arrow={false}
    >
      {trigger}
    </Popover>
  )
}
