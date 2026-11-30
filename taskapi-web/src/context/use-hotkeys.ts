import { useEffect, useRef } from 'react'

/** Yazı alanında, değiştirici tuşla ya da açık bir pencere varken kısayollar çalışmaz. */
function shouldIgnore(event: KeyboardEvent) {
  if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey) return true

  const target = event.target as HTMLElement | null
  if (target && (target.isContentEditable || target.closest('input, textarea, select, [role="combobox"]'))) return true

  return Array.from(document.querySelectorAll<HTMLElement>('.ant-modal-wrap, .ant-drawer-content-wrapper'))
    .some(element => element.offsetParent !== null || getComputedStyle(element).display !== 'none')
}

/**
 * Tek tuş kısayolları: { n: yeniGörev, '/': araAlanı }. Tuşlar KeyboardEvent.key ile eşleşir.
 * "g d" gibi iki adımlı diziler de verilebilir (ikinci tuş 1 sn içinde).
 */
export function useHotkeys(map: Record<string, () => void>, enabled = true) {
  const mapRef = useRef(map)
  const pending = useRef<{ key: string; at: number } | null>(null)

  useEffect(() => {
    mapRef.current = map
  })

  useEffect(() => {
    if (!enabled) return

    function onKeyDown(event: KeyboardEvent) {
      if (shouldIgnore(event)) return

      const key = event.key.length === 1 ? event.key.toLowerCase() : event.key
      const handlers = mapRef.current
      const previous = pending.current

      if (previous && Date.now() - previous.at < 1000) {
        const sequence = handlers[previous.key + ' ' + key]
        pending.current = null
        if (sequence) {
          event.preventDefault()
          sequence()
          return
        }
      }

      if (Object.keys(handlers).some(name => name.startsWith(key + ' '))) {
        pending.current = { key, at: Date.now() }
        return
      }

      const handler = handlers[key] ?? handlers[event.key]
      if (handler) {
        event.preventDefault()
        handler()
      }
    }

    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [enabled])
}

/** Sayfadaki arama kutusuna odaklanır ([data-shortcut-search] taşıyan ilk alan). */
export function focusPageSearch() {
  const input = document.querySelector<HTMLInputElement>('[data-shortcut-search]')
  input?.focus()
  input?.select()
}
