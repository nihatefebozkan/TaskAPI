import { useState } from 'react'
import type { ReactNode } from 'react'
import { DownOutlined } from '@ant-design/icons'
import { Popover } from 'antd'
import './styles/index.css'

export type StatItem = {
  key: string
  label: ReactNode
  value: ReactNode
  icon?: ReactNode
  /** Verilirse öğe tıklanabilir olur ve ayrıntılar açılır kutuda gösterilir. */
  details?: {
    title: ReactNode
    content: ReactNode
  }
}

export default function StatBar({ items }: { items: StatItem[] }) {
  const [openKey, setOpenKey] = useState<string | null>(null)

  if (items.length === 0) return null

  return (
    <dl className="stat-bar">
      {items.map(item => (
        <div
          key={item.key}
          className={'stat-bar__item' + (item.details ? ' stat-bar__item--interactive' : '')}
        >
          {item.icon && <span className="stat-bar__icon" aria-hidden="true">{item.icon}</span>}

          <div className="stat-bar__text">
            <dt className="stat-bar__label">{item.label}</dt>
            <dd className="stat-bar__value">
              {item.details ? (
                <Popover
                  trigger="click"
                  placement="bottomLeft"
                  arrow={false}
                  open={openKey === item.key}
                  onOpenChange={open => setOpenKey(open ? item.key : null)}
                  rootClassName="stat-bar__popover"
                  title={item.details.title}
                  content={item.details.content}
                >
                  <button
                    type="button"
                    aria-haspopup="dialog"
                    aria-expanded={openKey === item.key}
                    className="stat-bar__trigger"
                  >
                    {item.value}
                    <DownOutlined className="stat-bar__chevron" aria-hidden="true" />
                  </button>
                </Popover>
              ) : item.value}
            </dd>
          </div>
        </div>
      ))}
    </dl>
  )
}
