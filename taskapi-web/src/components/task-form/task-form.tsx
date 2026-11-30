import { useState } from 'react'
import { Form, Input, Select } from 'antd'
import type { FormInstance } from 'antd'
import { useTranslation } from 'react-i18next'
import type { TaskInput } from '../../types/task'
import DateField from '../date-field/date-field'
import FormRow from '../form-row/form-row'
import './styles/index.css'

type TaskFormProps = {
    form: FormInstance<TaskInput>
    disabled: boolean
    showState: boolean
    locked: boolean
    stateOptions: { value: number; label: string }[]
    priorityOptions: { value: number; label: string }[]
    assigneeOptions?: { value: number; label: string }[]
    candidateOptions?: { value: number; label: string }[]
    /** Görev tarihleri bu aralığın (proje süresinin) dışına çıkamaz. */
    projectStart?: Date
    projectEnd?: Date
    onFinish: (values: TaskInput) => void
}

function later(a: Date | undefined, b: Date | undefined) {
    if (!a) return b
    if (!b) return a
    return a > b ? a : b
}

// Formdaki yerel 'YYYY-MM-DDTHH:mm' değerini karşılaştırma için Date'e çevirir.
function toDate(value: string | undefined | null) {
    if (!value) return undefined
    const date = new Date(value)
    return Number.isNaN(date.getTime()) ? undefined : date
}

export default function TaskForm({
    form, disabled, showState, locked, stateOptions, priorityOptions, assigneeOptions, candidateOptions,
    projectStart, projectEnd, onFinish,
}: TaskFormProps) {
    const { t } = useTranslation()
    // Pencere açıldığı an: yeni görev geçmişte başlayamaz.
    const [openedAt] = useState(() => new Date())
    const creating = !showState
    const startValue = toDate(Form.useWatch('startDate', form))
    const dueValue = toDate(Form.useWatch('dueDate', form))

    const bounds = {
        startDate: {
            min: creating ? later(openedAt, projectStart) : projectStart,
            max: dueValue ?? projectEnd,
        },
        dueDate: {
            min: startValue ?? (creating ? later(openedAt, projectStart) : projectStart),
            max: projectEnd,
        },
    }
    const assigneeId = Form.useWatch('assigneeId', form)
    const candidateIds = Form.useWatch('candidateIds', form)
    const candidatesOnly = assigneeId == null && (candidateIds?.length ?? 0) > 0
    const required = [{ required: true, message: t('taskUi.required') }]

    return (
        <Form<TaskInput>
            form={form}
            layout="vertical"
            disabled={disabled}
            onFinish={onFinish}
            className="task-form"
        >
            <Form.Item name="title" label={t('taskUi.title')} rules={required}>
                <Input disabled={disabled || locked} />
            </Form.Item>

            <Form.Item
                name="description"
                label={t('taskUi.description')}
                rules={[{ max: 2000, message: t('taskUi.descriptionTooLong') }]}
            >
                <Input.TextArea rows={4} maxLength={2000} showCount placeholder={t('taskUi.descriptionOptional')} disabled={disabled || locked} />
            </Form.Item>

            <FormRow>
                {(['startDate', 'dueDate'] as const).map((field) => (
                    <Form.Item
                        key={field}
                        name={field}
                        label={t('taskUi.' + field)}
                        rules={required}
                    >
                        <DateField
                            withTime
                            defaultTime={field === 'dueDate' ? '18:00' : '09:00'}
                            min={bounds[field].min}
                            max={bounds[field].max}
                            placeholder={t('dates.pick')}
                            disabled={disabled || locked}
                        />
                    </Form.Item>
                ))}
            </FormRow>

            <FormRow>
                <Form.Item
                    name="state"
                    label={t('taskUi.state')}
                    hidden={!showState}
                    rules={required}
                >
                    <Select options={stateOptions} />
                </Form.Item>

                <Form.Item name="priority" label={t('taskUi.priority')} rules={required}>
                    <Select options={priorityOptions} />
                </Form.Item>
            </FormRow>

            {(assigneeOptions || candidateOptions) && (
                <p className="task-form__section">{t('taskUi.assignmentSection')}</p>
            )}

            <FormRow>
            {assigneeOptions && (
                <Form.Item
                    name="assigneeId"
                    label={t('taskUi.assignee')}
                    extra={candidatesOnly ? t('taskUi.assigneeLockedHint') : undefined}
                >
                    <Select
                        allowClear
                        disabled={disabled || candidatesOnly}
                        placeholder={t('taskUi.unassigned')}
                        options={assigneeOptions}
                    />
                </Form.Item>
            )}

            {candidateOptions && (
                <Form.Item
                    name="candidateIds"
                    label={t('taskUi.candidates')}
                    extra={assigneeId != null ? t('taskUi.candidatesLockedHint') : undefined}
                >
                    <Select
                        mode="multiple"
                        allowClear
                        disabled={disabled || assigneeId != null}
                        placeholder={t('taskUi.selectCandidates')}
                        options={candidateOptions}
                    />
                </Form.Item>
            )}
            </FormRow>
        </Form>
    )
}