import type { ReactNode } from 'react'
import './styles/index.css'

export type DonutSegment = {
  key: string
  label: ReactNode
  value: number
  /** CSS rengi; tema değişkeni önerilir (ör. var(--app-primary)). */
  color: string
}

type DonutChartProps = {
  segments: DonutSegment[]
  /** Ortadaki büyük sayı ve altındaki açıklama. */
  total?: ReactNode
  caption?: ReactNode
  /** Ekran okuyucu için grafiğin özeti. */
  label: string
  size?: number
}

const stroke = 14

/** Bağımlılıksız SVG halka grafik; yanında renk açıklamalı lejant. */
export default function DonutChart({ segments, total, caption, label, size = 168 }: DonutChartProps) {
  const radius = (size - stroke) / 2
  const circumference = 2 * Math.PI * radius
  const sum = segments.reduce((acc, item) => acc + item.value, 0)

  const arcs = segments.reduce<{ offset: number; items: (DonutSegment & { length: number; offset: number })[] }>(
    (acc, item) => {
      const length = sum === 0 ? 0 : (item.value / sum) * circumference
      acc.items.push({ ...item, length, offset: acc.offset })
      acc.offset += length
      return acc
    },
    { offset: 0, items: [] },
  ).items

  return (
    <div className="donut-chart">
      <div className="donut-chart__figure" style={{ width: size, height: size }}>
        <svg width={size} height={size} viewBox={`0 0 ${size} ${size}`} role="img" aria-label={label}>
          <circle
            cx={size / 2} cy={size / 2} r={radius}
            fill="none" stroke="var(--app-surface-muted)" strokeWidth={stroke}
          />
          {arcs.filter(item => item.length > 0).map(item => (
            <circle
              key={item.key}
              cx={size / 2} cy={size / 2} r={radius}
              fill="none"
              stroke={item.color}
              strokeWidth={stroke}
              strokeDasharray={`${item.length} ${circumference - item.length}`}
              strokeDashoffset={-item.offset}
              transform={`rotate(-90 ${size / 2} ${size / 2})`}
            />
          ))}
        </svg>
        {(total !== undefined || caption) && (
          <div className="donut-chart__center" aria-hidden="true">
            {total !== undefined && <strong className="donut-chart__total">{total}</strong>}
            {caption && <span className="donut-chart__caption">{caption}</span>}
          </div>
        )}
      </div>

      <ul className="donut-chart__legend">
        {segments.map(item => (
          <li key={item.key} className="donut-chart__item">
            <span className="donut-chart__swatch" style={{ background: item.color }} aria-hidden="true" />
            <span className="donut-chart__label">{item.label}</span>
            <strong className="donut-chart__value">{item.value}</strong>
            <span className="donut-chart__percent">
              {sum === 0 ? '0%' : `${Math.round((item.value / sum) * 100)}%`}
            </span>
          </li>
        ))}
      </ul>
    </div>
  )
}
