import { DatePicker, Grid } from 'antd'
import dayjs from 'dayjs'
import type { Dayjs } from 'dayjs'
import { useTranslation } from 'react-i18next'
import { displayFormat, localValueFormat } from '../../utils/date'
import './styles/index.css'

/** Form değeri: yerel gün olarak [başlangıç, bitiş]; boşsa undefined. */
export type DateRangeValue = [string, string] | undefined

type DateRangeFieldProps = {
  value?: DateRangeValue
  onChange?: (value: DateRangeValue) => void
  disabled?: boolean
  id?: string
  'aria-label'?: string
}

/** Filtrelerde "en erken – en geç" çiftini tek seçicide toplar; sık kullanılan aralıklar hazır gelir. */
export default function DateRangeField({ value, onChange, disabled, id, 'aria-label': ariaLabel }: DateRangeFieldProps) {
  const { t, i18n } = useTranslation()
  const language = i18n.resolvedLanguage ?? 'tr'
  const today = dayjs()
  // Telefonda (<576px) iki ay yan yana sığmaz: tek panel, hazır aralıklar üstte.
  const isPhone = Grid.useBreakpoint().sm === false

  const presets: { label: string; value: [Dayjs, Dayjs] }[] = [
    { label: t('dates.today'), value: [today.startOf('day'), today.endOf('day')] },
    { label: t('dates.thisWeek'), value: [today.startOf('week'), today.endOf('week')] },
    { label: t('dates.thisMonth'), value: [today.startOf('month'), today.endOf('month')] },
    { label: t('dates.last7Days'), value: [today.subtract(6, 'day'), today] },
    { label: t('dates.next7Days'), value: [today, today.add(6, 'day')] },
  ]

  return (
    <DatePicker.RangePicker
      id={id}
      aria-label={ariaLabel}
      className="date-range-field"
      classNames={isPhone ? { popup: { root: 'date-range-field__popup--phone' } } : undefined}
      placement={isPhone ? 'bottomLeft' : undefined}
      disabled={disabled}
      allowEmpty={[true, true]}
      format={displayFormat(language, false)}
      placeholder={[t('dates.from'), t('dates.to')]}
      presets={presets}
      value={value ? [value[0] ? dayjs(value[0]) : null, value[1] ? dayjs(value[1]) : null] : null}
      onChange={(dates) => {
        const from = dates?.[0]?.format(localValueFormat.date) ?? ''
        const to = dates?.[1]?.format(localValueFormat.date) ?? ''
        onChange?.(from || to ? [from, to] : undefined)
      }}
    />
  )
}
