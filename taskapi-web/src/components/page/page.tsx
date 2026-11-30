import type { ComponentProps, ReactNode } from 'react'
import { useDocumentTitle } from '../../common/document-title'
import PageHeader from '../page-header/page-header'
import './styles/index.css'

type PageProps = ComponentProps<typeof PageHeader> & {
  className?: string
  /** Sekme başlığı; verilmezse metin olan sayfa başlığı kullanılır. */
  documentTitle?: string
  children: ReactNode
}

/** Her modül sayfasının ortak iskeleti: başlık alanı + dikey aralıklı içerik. */
export default function Page({ className, documentTitle, children, ...header }: PageProps) {
  useDocumentTitle(documentTitle ?? (typeof header.title === 'string' ? header.title : null))

  return (
    <div className={'page' + (className ? ' ' + className : '')}>
      <PageHeader {...header} />
      {children}
    </div>
  )
}
