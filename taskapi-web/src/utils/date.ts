export function parseDate(value: string): Date {
  return new Date(/(?:Z|[+-]\d{2}:\d{2})$/i.test(value) ? value : value + 'Z')
}

/*
 * Tarih gösterim kuralı:
 * - Gün alanları (başlangıç/bitiş tarihi, son tarih) her yerde formatDay ile, saatsiz.
 * - Zaman damgaları (oluşturulma, güncellenme, silinme) formatDateTime ile, saatli.
 */

export function formatDate(value: string, language: string): string {
  const date = parseDate(value)
  if (Number.isNaN(date.getTime())) return '—'

  return new Intl.DateTimeFormat(
    language === 'en' ? 'en-US' : 'tr-TR',
    {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      hourCycle: 'h23',
    },
  ).format(date)
}

// Zaman damgaları için açık ad; formatDate ile aynı çıktı.
export const formatDateTime = formatDate

// API'den gelen anı gün seçicinin form değerine çevirir: yerel 'YYYY-MM-DD'.
export function toLocalDay(value: string): string {
  const date = parseDate(value)
  if (Number.isNaN(date.getTime())) return ''

  return new Date(date.getTime() - date.getTimezoneOffset() * 60_000)
    .toISOString().slice(0, 10)
}

// Formdaki 'YYYY-MM-DD' değerini yerel gece yarısına çevirir (new Date('YYYY-MM-DD') UTC sayar, kullanılmaz).
export function parseDay(value: string | null | undefined): Date | undefined {
  if (!value) return undefined
  const [year, month, day] = value.split('-').map(Number)
  if (!year || !month || !day) return undefined
  return new Date(year, month - 1, day)
}

type DayOptions = {
  /** Kayıtlı değer; gün değişmediyse aynen geri gönderilir. */
  original?: string
  /** Proje sınırı: seçilen gün sınırın düştüğü günse an sınıra çekilir. */
  min?: Date
  max?: Date
}

/*
 * Tarihler yalnız gün olarak seçilir; API'ye an olarak gider:
 * - Başlangıç: günün başı. Bugün seçildiyse şu an (sunucu oluşturulma anından önceki başlangıcı reddeder).
 * - Bitiş / son tarih: günün sonu (23:59:59). Bugün biten iş akşama kadar gecikmiş sayılmaz, proje gün boyu açık kalır.
 */
export function dayStartToApi(value: string, { original, min }: DayOptions = {}): string {
  if (original && value === toLocalDay(original)) return original

  const day = parseDay(value)
  if (!day) return value

  const now = new Date()
  const isToday = day.toDateString() === now.toDateString()
  const time = Math.max(day.getTime(), min?.getTime() ?? 0, isToday ? now.getTime() : 0)
  return new Date(time).toISOString()
}

export function dayEndToApi(value: string, { original, max }: DayOptions = {}): string {
  if (original && value === toLocalDay(original)) return original

  const day = parseDay(value)
  if (!day) return value

  day.setHours(23, 59, 59, 0)
  const time = Math.min(day.getTime(), max?.getTime() ?? Infinity)
  return new Date(time).toISOString()
}

// Kart gibi dar alanlarda saat olmadan yalnız gün.
export function formatDay(value: string, language: string): string {
  const date = parseDate(value)
  if (Number.isNaN(date.getTime())) return '—'

  return new Intl.DateTimeFormat(
    language === 'en' ? 'en-US' : 'tr-TR',
    { day: '2-digit', month: '2-digit', year: 'numeric' },
  ).format(date)
}

// Tarih seçicilerin form değeri: yerel gün, 'YYYY-MM-DD'.
export const dayValueFormat = 'YYYY-MM-DD'

// Ekranda gösterilen biçim dile göre değişir.
export function displayFormat(language: string): string {
  return language === 'en' ? 'MM/DD/YYYY' : 'DD.MM.YYYY'
}

// "3 dakika önce", "2 gün önce": commit ve senkron zamanları için.
export function formatRelative(value: string, language: string, now = Date.now()): string {
  const date = parseDate(value)
  if (Number.isNaN(date.getTime())) return '—'

  const seconds = Math.round((date.getTime() - now) / 1000)
  const format = new Intl.RelativeTimeFormat(language === 'en' ? 'en' : 'tr', { numeric: 'auto' })
  const steps: [Intl.RelativeTimeFormatUnit, number][] = [['year', 31_536_000], ['month', 2_592_000], ['day', 86_400], ['hour', 3_600], ['minute', 60]]

  for (const [unit, size] of steps) {
    if (Math.abs(seconds) >= size) return format.format(Math.round(seconds / size), unit)
  }
  return format.format(0, 'minute')
}
