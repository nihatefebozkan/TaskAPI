import { useEffect, useRef } from 'react'
import type { ReactNode } from 'react'
import { Alert, App } from 'antd'
import './styles/index.css'

export type Notice = {
  type: 'success' | 'info' | 'warning' | 'error'
  title: ReactNode
  description?: ReactNode
  action?: ReactNode
  /**
   * Verilirse bildirim kapatılabilir. Başarı bildirimi onClose ile verilirse sayfaya eklenmez;
   * sağ üstte kısa süreli bildirim olarak gösterilip hemen kapatılır.
   */
  onClose?: () => void
}

type NoticeStackProps = {
  /** false/null/undefined/'' olan öğeler atlanır; böylece koşullar dizi içinde yazılabilir. */
  notices: (Notice | false | null | undefined | '')[]
  inset?: boolean
}

function NoticeItem({ notice }: { notice: Notice }) {
  const { type, onClose } = notice

  return (
    <Alert
      type={type}
      showIcon
      title={notice.title}
      description={notice.description}
      action={notice.action}
      closable={onClose ? { onClose } : false}
      className={'notice-stack__item notice-stack__item--' + type}
    />
  )
}

// Başarı bildirimi içeriği itmesin diye sağ üstte geçici gösterilir.
function SuccessToast({ notice }: { notice: Notice }) {
  const { message } = App.useApp()
  const closeRef = useRef(notice.onClose)

  useEffect(() => {
    closeRef.current = notice.onClose
  })

  useEffect(() => {
    // Aynı anahtar: geliştirme modundaki çift çalıştırmada ya da art arda aynı mesajda tek bildirim kalır.
    void message.success({ key: 'success:' + String(notice.title), content: notice.title, duration: 4 })
    closeRef.current?.()
  }, [message, notice.title])

  return null
}

export default function NoticeStack({ notices, inset = false }: NoticeStackProps) {
  const all = notices.filter((notice): notice is Notice => Boolean(notice))
  const toasts = all.filter(notice => notice.type === 'success' && notice.onClose)
  const visible = all.filter(notice => !toasts.includes(notice))

  if (visible.length === 0) {
    return toasts.map((notice, index) => <SuccessToast key={'toast' + index} notice={notice} />)
  }

  return (
    <div
      role="status"
      aria-live="polite"
      className={'notice-stack' + (inset ? ' notice-stack--inset' : '')}
    >
      {toasts.map((notice, index) => <SuccessToast key={'toast' + index} notice={notice} />)}
      {visible.map((notice, index) => (
        <NoticeItem key={notice.type + index} notice={notice} />
      ))}
    </div>
  )
}
