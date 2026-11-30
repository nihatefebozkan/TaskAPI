import { Component } from 'react'
import type { ErrorInfo, ReactNode } from 'react'
import { ReloadOutlined, WarningOutlined } from '@ant-design/icons'
import { Button } from 'antd'
import { useTranslation } from 'react-i18next'
import EmptyState from '../empty-state/empty-state'
import './styles/index.css'

function ErrorFallback({ onRetry }: { onRetry: () => void }) {
  const { t } = useTranslation()

  return (
    <div className="error-boundary" role="alert">
      <EmptyState
        bordered
        icon={<WarningOutlined />}
        title={t('crash.title')}
        description={t('crash.hint')}
        action={
          <Button type="primary" icon={<ReloadOutlined />} onClick={onRetry}>
            {t('crash.retry')}
          </Button>
        }
      />
    </div>
  )
}

type ErrorBoundaryProps = {
  children: ReactNode
  /** Değişince (ör. sayfa adresi) hata durumu sıfırlanır; kullanıcı başka sayfaya geçebilir. */
  resetKey?: unknown
}

type ErrorBoundaryState = {
  failed: boolean
  failedKey: unknown
}

/** Bir bileşen çökerse tüm uygulamanın beyaz ekrana düşmesini engeller. */
export default class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  state: ErrorBoundaryState = { failed: false, failedKey: undefined }

  static getDerivedStateFromError(): Partial<ErrorBoundaryState> {
    return { failed: true }
  }

  static getDerivedStateFromProps(
    props: ErrorBoundaryProps,
    state: ErrorBoundaryState,
  ): Partial<ErrorBoundaryState> | null {
    if (state.failed && state.failedKey !== props.resetKey) {
      return state.failedKey === undefined
        ? { failedKey: props.resetKey }
        : { failed: false, failedKey: undefined }
    }
    return null
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    console.error(error, info.componentStack)
  }

  private retry = () => {
    this.setState({ failed: false, failedKey: undefined })
  }

  render() {
    return this.state.failed ? <ErrorFallback onRetry={this.retry} /> : this.props.children
  }
}
