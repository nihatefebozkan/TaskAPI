import { useEffect } from 'react'
import { brandName } from './brand'

/** Tarayıcı sekmesinde "Sayfa · TaskAPI" yazar; başlık yoksa yalnız ürün adı. */
export function useDocumentTitle(title: string | null | undefined) {
  useEffect(() => {
    document.title = title ? `${title} · ${brandName}` : brandName
  }, [title])
}
