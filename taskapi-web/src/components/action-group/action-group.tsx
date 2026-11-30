import type { ReactNode } from 'react'
import './styles/index.css'

type ActionGroupProps = {
  align?: 'start' | 'end'
  children: ReactNode
}

/** Tablo satırı ya da pencere altındaki düğmeleri sarılabilir bir sırada toplar. */
export default function ActionGroup({ align = 'start', children }: ActionGroupProps) {
  return (
    <div className={'action-group' + (align === 'end' ? ' action-group--end' : '')}>
      {children}
    </div>
  )
}
