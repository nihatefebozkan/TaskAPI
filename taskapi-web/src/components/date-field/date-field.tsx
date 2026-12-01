import { DatePicker, Grid } from 'antd'
import dayjs from 'dayjs'
import type { Dayjs } from 'dayjs'
import { useTranslation } from 'react-i18next'
import { dayValueFormat, displayFormat } from '../../utils/date'
import './styles/index.css'

type DateFieldProps = {
  /** Form değeri: yerel gün, 'YYYY-MM-DD'. Saat seçilmez. */
  value?: string | null
  onChange?: (value: string | undefined) => void
  /** Seçilebilecek en erken / en geç gün; dışındaki günler kapalı görünür. */
  min?: Date
  max?: Date
  disabled?: boolean
  placeholder?: string
  id?: string
  'aria-label'?: string
}

/** AntD gün seçicisini formun metin değeriyle konuşturur; tüm tarih alanları bunu kullanır. */
export default function DateField({
  value, onChange, min, max, disabled, placeholder, id, 'aria-label': ariaLabel,
}: DateFieldProps) {
  const { i18n } = useTranslation()
  const isPhone = Grid.useBreakpoint().sm === false
  const language = i18n.resolvedLanguage ?? 'tr'
  const parsed = value ? dayjs(value) : null
  const current = parsed?.isValid() ? parsed : null
  const lower = min ? dayjs(min) : null
  const upper = max ? dayjs(max) : null

  function disabledDate(day: Dayjs) {
    return (lower !== null && day.isBefore(lower, 'day')) || (upper !== null && day.isAfter(upper, 'day'))
  }

  return (
    <DatePicker
      id={id}
      aria-label={ariaLabel}
      className="date-field"
      placement={isPhone ? 'bottomLeft' : undefined}
      value={current}
      disabled={disabled}
      placeholder={placeholder}
      format={displayFormat(language)}
      disabledDate={disabledDate}
      onChange={(next: Dayjs | null) => onChange?.(next ? next.format(dayValueFormat) : undefined)}
    />
  )
}
