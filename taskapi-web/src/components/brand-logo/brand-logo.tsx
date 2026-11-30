import type { ReactNode } from 'react'
import { brandName } from '../../common/brand'
import './styles/index.css'


type BrandLogoProps = {
  size?: 'md' | 'lg'
  showName?: boolean
  /** Amblemin içinde harf yerine gösterilecek simge (ör. telefonda menü çizgileri). */
  mark?: ReactNode
}

export default function BrandLogo({ size = 'md', showName = false, mark }: BrandLogoProps) {
  return (
    <span className={'brand-logo brand-logo--' + size}>
      <span className="brand-logo__mark" aria-hidden="true">{mark ?? brandName.charAt(0)}</span>
      {showName && <span className="brand-logo__name">{brandName}</span>}
    </span>
  )
}
