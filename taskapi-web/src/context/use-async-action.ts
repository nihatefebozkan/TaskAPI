import { useCallback, useEffect, useRef, useState } from 'react'
import { useSessionCheck } from './use-session-check'
import { getErrorKey } from '../utils/errors'

/**
 * Ortak işlem kancası: aynı anda tek işlem, meşgul durumu, hata anahtarı ve oturum düşmesi.
 * run(...) işlem sürerken yeniden çağrılırsa yok sayılır; bileşen kapanmışsa sonuç uygulanmaz.
 */
export function useAsyncAction(fallbackErrorKey?: string) {
  const sessionLost = useSessionCheck()
  const [busy, setBusy] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const mounted = useRef(false)
  const running = useRef(false)

  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])

  const run = useCallback(async <T,>(action: () => Promise<T>, onDone?: (result: T) => void) => {
    if (running.current) return

    running.current = true
    setBusy(true)
    setErrorKey(null)

    try {
      const result = await action()
      if (mounted.current) onDone?.(result)
    } catch (error) {
      if (!mounted.current || sessionLost()) return
      setErrorKey(getErrorKey(error, fallbackErrorKey))
    } finally {
      running.current = false
      if (mounted.current) setBusy(false)
    }
  }, [fallbackErrorKey, sessionLost])

  return { busy, errorKey, setErrorKey, run, mounted, sessionLost }
}
