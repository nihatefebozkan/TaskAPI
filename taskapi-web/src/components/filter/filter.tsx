import { useEffect, useRef, useState } from 'react'
import { CalendarOutlined, CloseOutlined, DownOutlined } from '@ant-design/icons'
import { Button, Form, Input, Select } from 'antd'
import { useTranslation } from 'react-i18next'
import DateRangeField from '../date-range-field/date-range-field'
import type { DateRangeValue } from '../date-range-field/date-range-field'
import './styles/index.css'

type FieldKind = 'select' | 'text' | 'dateRange'

type FilterField = {
  name: string
  label: string
  kind: FieldKind
  extra?: boolean
  /** dateRange alanının dışarıya hangi iki anahtarla verileceği (en erken, en geç). */
  range?: [string, string]
}

export type FilterModule = 'tasks' | 'users'
export type FilterValues = Record<string, string | number | undefined>
type FormValues = Record<string, string | number | DateRangeValue>
export type FilterOptions = Record<string, { value: number | string; label: string }[]>

// Modüle özel filtreler: bir modüle alan eklemek ya da çıkarmak için yalnız bu listeyi değiştir.
// extra: true olan alanlar "Tarih filtreleri" butonunun arkasındaki açılır bölmede görünür.
// dateRange alanı ekranda tek seçicidir; onApply'a range'deki iki anahtar olarak gider.
const filterFields: Record<FilterModule, FilterField[]> = {
  tasks: [
    { name: 'search', label: 'taskUi.search', kind: 'text' },
    { name: 'assignee', label: 'taskUi.assignee', kind: 'select' },
    { name: 'state', label: 'taskUi.state', kind: 'select' },
    { name: 'priority', label: 'taskUi.priority', kind: 'select' },
    { name: 'label', label: 'labels.filter', kind: 'select' },
    {
      name: 'startDateRange',
      label: 'taskUi.startDateRange',
      kind: 'dateRange',
      extra: true,
      range: ['startDateFrom', 'startDateTo'],
    },
    {
      name: 'dueDateRange',
      label: 'taskUi.dueDateRange',
      kind: 'dateRange',
      extra: true,
      range: ['dueDateFrom', 'dueDateTo'],
    },
  ],
  users: [
    { name: 'username', label: 'username', kind: 'text' },
    { name: 'roleId', label: 'users.role', kind: 'select' },
    {
      name: 'createdRange',
      label: 'users.createdRange',
      kind: 'dateRange',
      extra: true,
      range: ['createdFrom', 'createdTo'],
    },
  ],
}

type FilterProps = {
  module: FilterModule
  options?: FilterOptions
  disabled?: boolean
  /** Açılışta doldurulacak değerler (ör. adres çubuğundan); onApply ile aynı düz biçim. */
  initialValues?: FilterValues
  onApply: (values: FilterValues) => void
  onClear: () => void
}

function hasValue(value: unknown) {
  return value !== undefined && value !== null && value !== ''
}

// Aralık seçicinin [en erken, en geç] değerini modülün beklediği iki ayrı anahtara açar.
function toFilterValues(fields: FilterField[], values: FormValues): FilterValues {
  const result: FilterValues = {}

  for (const field of fields) {
    const value = values[field.name]

    if (field.kind === 'dateRange' && field.range) {
      const [from, to] = Array.isArray(value) ? value : ['', '']
      result[field.range[0]] = from || undefined
      result[field.range[1]] = to || undefined
    } else if (!Array.isArray(value)) {
      result[field.name] = value
    }
  }

  return result
}

// Düz değerleri forma çevirir: aralık alanının iki anahtarı tek seçici değerine toplanır.
function toFormValues(fields: FilterField[], values: FilterValues): FormValues {
  const result: FormValues = {}

  for (const field of fields) {
    if (field.kind === 'dateRange' && field.range) {
      const from = values[field.range[0]]
      const to = values[field.range[1]]
      if (from || to) result[field.name] = [String(from ?? ''), String(to ?? '')] as DateRangeValue
    } else if (hasValue(values[field.name])) {
      result[field.name] = values[field.name] as string | number
    }
  }

  return result
}

export default function Filter({
  module, options = {}, disabled = false, initialValues, onApply, onClear,
}: FilterProps) {
  const { t } = useTranslation()
  const [form] = Form.useForm<FormValues>()
  const fields = filterFields[module]
  // İlk değerler yalnız açılışta okunur; sonrasında form kendi durumunu yönetir.
  const [startValues] = useState(() => toFormValues(fields, initialValues ?? {}))
  const [extraOpen, setExtraOpen] = useState(
    () => fields.some(field => field.extra && hasValue(startValues[field.name])),
  )
  const timer = useRef<number | undefined>(undefined)
  const values = Form.useWatch([], form) ?? {}

  const mainFields = fields.filter(field => !field.extra)
  const extraFields = fields.filter(field => field.extra)
  const extraCount = extraFields.filter(field => hasValue(values[field.name])).length
  const hasFilters = fields.some(field => hasValue(values[field.name]))

  useEffect(() => () => window.clearTimeout(timer.current), [])

  function scheduleApply() {
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(() => form.submit(), 300)
  }

  function clear() {
    window.clearTimeout(timer.current)
    // resetFields ilk değerlere döner; temizlemede tüm alanlar boşaltılır.
    form.setFieldsValue(Object.fromEntries(fields.map(field => [field.name, undefined])))
    onClear()
  }

  function renderMainField(field: FilterField) {
    const label = t(field.label)

    return (
      <Form.Item key={field.name} name={field.name} noStyle>
        {field.kind === 'select' ? (
          <Select
            allowClear
            aria-label={label}
            placeholder={label}
            options={options[field.name] ?? []}
            popupMatchSelectWidth={false}
            className="filter__control--select"
          />
        ) : (
          <Input
            allowClear
            aria-label={label}
            placeholder={label}
            maxLength={256}
            className="filter__control--text"
            data-shortcut-search={field.name === 'search' || field.name === 'q' ? '' : undefined}
          />
        )}
      </Form.Item>
    )
  }

  return (
    <Form<FormValues>
      form={form}
      initialValues={startValues}
      layout="vertical"
      disabled={disabled}
      onFinish={values => onApply(toFilterValues(fields, values))}
      onValuesChange={scheduleApply}
      className="filter"
    >
      <div className="filter__bar" role="group" aria-label={t('taskUi.filters')}>
        {mainFields.map(renderMainField)}

        {extraFields.length > 0 && (
          <Button
            icon={<CalendarOutlined />}
            aria-expanded={extraOpen}
            aria-controls={module + '-filter-extra'}
            className={'filter__toggle' + (extraCount > 0 ? ' filter__toggle--active' : '')}
            onClick={() => setExtraOpen(open => !open)}
          >
            {t('taskUi.dateFilters')}
            {extraCount > 0 && <span className="filter__count">{extraCount}</span>}
            <DownOutlined className="filter__chevron" aria-hidden="true" />
          </Button>
        )}

        {hasFilters && (
          <Button type="text" icon={<CloseOutlined />} className="filter__clear" onClick={clear}>
            {t('taskUi.clearFilters')}
          </Button>
        )}
      </div>

      {extraFields.length > 0 && (
        <div
          id={module + '-filter-extra'}
          className={'filter__extra' + (extraOpen ? ' filter__extra--open' : '')}
          inert={!extraOpen}
        >
          <div className="filter__extra-inner">
            <div className="filter__extra-grid">
              {extraFields.map(field => (
                <Form.Item key={field.name} name={field.name} label={t(field.label)}>
                  <DateRangeField aria-label={t(field.label)} />
                </Form.Item>
              ))}
            </div>
          </div>
        </div>
      )}
    </Form>
  )
}
