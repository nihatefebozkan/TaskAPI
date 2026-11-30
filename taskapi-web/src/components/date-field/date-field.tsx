import { DatePicker, Grid } from 'antd'
import type { DatePickerProps } from 'antd'
import dayjs from 'dayjs'
import type { Dayjs } from 'dayjs'
import { useTranslation } from 'react-i18next'
import { displayFormat, localValueFormat } from '../../utils/date'
import './styles/index.css'

type DateFieldProps = {
  /** Form değeri: yerel saatle 'YYYY-MM-DDTHH:mm' (withTime) ya da 'YYYY-MM-DD'. */
  value?: string | null
  onChange?: (value: string | undefined) => void
  withTime?: boolean
  /** Saat seçilmeden gün seçilirse kullanılacak saat ('HH:mm'), ör. başlangıç 09:00, bitiş 18:00. */
  defaultTime?: string
  /** Seçilebilecek en erken / en geç an; dışındaki günler ve saatler kapalı görünür. */
  min?: Date
  max?: Date
  disabled?: boolean
  placeholder?: string
  id?: string
  'aria-label'?: string
}

// 'HH:mm' metnini bugünün o saatine çevirir (eklenti gerektirmeden).
function timeOfDay(value: string) {
  const [hour, minute] = value.split(':').map(Number)
  return dayjs().hour(hour || 0).minute(minute || 0).second(0).millisecond(0)
}

function range(from: number, to: number) {
  return Array.from({ length: Math.max(0, to - from) }, (_, index) => from + index)
}

/** AntD tarih seçicisini formun metin değeriyle konuşturur; tüm tarih/saat alanları bunu kullanır. */
export default function DateField({
  value, onChange, withTime = false, defaultTime = '09:00', min, max, disabled, placeholder, id, 'aria-label': ariaLabel,
}: DateFieldProps) {
  const { i18n } = useTranslation()
  // Telefonda saat sütunları takvimin altına iner; panel ekrana sığar, Tamam düğmesi görünür kalır.
  const isPhone = Grid.useBreakpoint().sm === false
  const language = i18n.resolvedLanguage ?? 'tr'
  const parsed = value ? dayjs(value) : null
  const current = parsed?.isValid() ? parsed : null
  const lower = min ? dayjs(min) : null
  const upper = max ? dayjs(max) : null

  function disabledDate(day: Dayjs) {
    return (lower !== null && day.isBefore(lower, 'day')) || (upper !== null && day.isAfter(upper, 'day'))
  }

  // Sınırın düştüğü günde, sınırın dışında kalan saat ve dakikalar da kapatılır.
  const disabledTime: DatePickerProps['disabledTime'] = (day) => {
    if (!day) return {}

    const onLower = lower !== null && day.isSame(lower, 'day')
    const onUpper = upper !== null && day.isSame(upper, 'day')

    return {
      disabledHours: () => [
        ...(onLower ? range(0, lower.hour()) : []),
        ...(onUpper ? range(upper.hour() + 1, 24) : []),
      ],
      disabledMinutes: (hour: number) => [
        ...(onLower && hour === lower.hour() ? range(0, lower.minute()) : []),
        ...(onUpper && hour === upper.hour() ? range(upper.minute() + 1, 60) : []),
      ],
    }
  }

  return (
    <DatePicker
      id={id}
      aria-label={ariaLabel}
      className="date-field"
      classNames={isPhone ? { popup: { root: 'date-field__popup--phone' } } : undefined}
      placement={isPhone ? 'bottomLeft' : undefined}
      value={current}
      disabled={disabled}
      placeholder={placeholder}
      format={displayFormat(language, withTime)}
      showTime={withTime ? { format: 'HH:mm', minuteStep: 5, defaultValue: timeOfDay(defaultTime) } : false}
      showNow={!withTime}
      needConfirm={withTime}
      disabledDate={disabledDate}
      disabledTime={withTime ? disabledTime : undefined}
      onChange={(next: Dayjs | null) =>
        onChange?.(next ? next.format(withTime ? localValueFormat.dateTime : localValueFormat.date) : undefined)}
    />
  )
}
