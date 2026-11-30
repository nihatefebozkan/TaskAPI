import type { ReactNode } from 'react'
import './styles/index.css'

type PanelProps = {
  title?: ReactNode
  description?: ReactNode
  extra?: ReactNode
  /** İçerik bir tabloysa iç boşluk kaldırılır, tablo kenarlara yaslanır. */
  flush?: boolean
  children: ReactNode
}

export default function Panel({ title, description, extra, flush = false, children }: PanelProps) {
  return (
    <section className="panel">
      {(title || extra) && (
        <div className="panel__header">
          <div>
            {title && <h2 className="panel__title">{title}</h2>}
            {description && <p className="panel__description">{description}</p>}
          </div>

          {extra && <div className="panel__extra">{extra}</div>}
        </div>
      )}

      <div className={'panel__body' + (flush ? ' panel__body--flush' : '')}>{children}</div>
    </section>
  )
}
