import type { ReactNode } from 'react'
import { Grid, Modal } from 'antd'
import './styles/index.css'

type DialogProps = {
  open: boolean
  title: ReactNode
  /** Başlığın altındaki kısa açıklama (ör. görev numarası, proje adı). */
  description?: ReactNode
  /** İşlem sürerken pencere kapatılamaz, düğmeler kilitlenir. */
  busy?: boolean
  width?: number
  okText?: ReactNode
  cancelText?: ReactNode
  /** Yalnız bilgi gösteren pencerelerde alt şerit gizlenir. */
  footer?: ReactNode | null
  okDanger?: boolean
  /** Onay düğmesi geçici olarak kapalı (ör. form eksik). */
  okDisabled?: boolean
  forceRender?: boolean
  onOk?: () => void
  onCancel: () => void
  children: ReactNode
}

export default function Dialog({
  open, title, description, busy = false, width = 560, okText, cancelText, footer, okDanger = false, okDisabled = false,
  forceRender, onOk, onCancel, children,
}: DialogProps) {
  // Telefonda pencere üste yaslanır ve ekranın neredeyse tamamını kullanır; sekme değişince zıplamaz.
  const isPhone = Grid.useBreakpoint().sm === false

  return (
    <Modal
      open={open}
      centered={!isPhone}
      width={width}
      className={'dialog' + (isPhone ? ' dialog--phone' : '')}
      forceRender={forceRender}
      title={
        <div className="dialog__title">
          <span className="dialog__heading">{title}</span>
          {description && <span className="dialog__description">{description}</span>}
        </div>
      }
      okText={okText}
      cancelText={cancelText}
      okButtonProps={{ danger: okDanger, disabled: okDisabled }}
      confirmLoading={busy}
      cancelButtonProps={{ disabled: busy }}
      closable={!busy}
      keyboard={!busy}
      mask={{ closable: !busy }}
      footer={footer}
      onOk={onOk}
      onCancel={() => { if (!busy) onCancel() }}
    >
      {children}
    </Modal>
  )
}
