import { useCallback, useMemo } from 'react'
import { useSearchParams } from 'react-router'

export type QueryValue = string | number | null | undefined
export type QueryPatch = Record<string, QueryValue>

type UpdateOptions = {
  /** true: tarayıcı geçmişine yeni kayıt ekler (Geri tuşu bu değişikliği geri alır). */
  push?: boolean
  state?: unknown
}

/**
 * Sayfa durumunu (süzgeç, arama, sıralama, açık kayıt) adres çubuğunda tutar;
 * yenileme, Geri/İleri ve paylaşılan bağlantı aynı ekranı açar. Boş değerler adresten silinir.
 */
export function useQueryState() {
  const [params, setParams] = useSearchParams()

  const values = useMemo(() => Object.fromEntries(params.entries()), [params])

  const update = useCallback((patch: QueryPatch, options: UpdateOptions = {}) => {
    setParams(current => {
      const next = new URLSearchParams(current)

      for (const [key, value] of Object.entries(patch)) {
        if (value === undefined || value === null || value === '') next.delete(key)
        else next.set(key, String(value))
      }

      return next
    }, { replace: !options.push, state: options.state })
  }, [setParams])

  return [values, update] as const
}

/** Adresteki değeri izin verilen seçeneklerden biriyse döndürür, değilse varsayılanı. */
export function pickQuery<T extends string>(value: string | undefined, allowed: readonly T[], fallback: T): T {
  return allowed.includes(value as T) ? value as T : fallback
}

/** Adresteki pozitif tam sayıyı döndürür; geçersizse undefined. */
export function queryNumber(value: string | undefined): number | undefined {
  const number = Number(value)
  return value && Number.isInteger(number) && number > 0 ? number : undefined
}
