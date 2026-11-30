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

export function toLocalInput(value: string): string {
  const date = parseDate(value)
  if (Number.isNaN(date.getTime())) return ''

  return new Date(date.getTime() - date.getTimezoneOffset() * 60_000)
    .toISOString().slice(0, 16)
}

export function toApiDate(value: string, original?: string): string {
  return original && value === toLocalInput(original)
    ? original
    : new Date(value).toISOString()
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

// Tarih seçicilerin form değeri: saatli alanda 'YYYY-MM-DDTHH:mm', yalnız günde 'YYYY-MM-DD' (yerel saat).
export const localValueFormat = {
  date: 'YYYY-MM-DD',
  dateTime: 'YYYY-MM-DDTHH:mm',
} as const

// Ekranda gösterilen biçim dile göre değişir.
export function displayFormat(language: string, withTime: boolean): string {
  const day = language === 'en' ? 'MM/DD/YYYY' : 'DD.MM.YYYY'
  return withTime ? day + ' HH:mm' : day
}
