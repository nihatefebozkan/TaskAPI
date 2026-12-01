import { useEffect, useState } from 'react'
import { Alert, Form, Input } from 'antd'
import { Trans, useTranslation } from 'react-i18next'
import { Dialog, NoticeStack } from '../../components'
import type { SourceRepository, SourceStatus } from '../../types/source'
import { getErrorKey } from '../../utils/errors'
import { connectSource } from '../../utils/sources'

type SourceConnectProps = {
  open: boolean
  projectId: number
  /** Bağlantı düzenleniyorsa mevcut depo; anahtar güvenlik gereği yeniden istenir. */
  current: SourceRepository | null
  onConnected: (status: SourceStatus) => void
  onCancel: () => void
}

type ConnectValues = { repository: string; branch?: string; token: string }

/** Yönetici GitHub deposunu bağlar: depo adresi, dal (boşsa varsayılan dal) ve erişim anahtarı. */
export default function SourceConnect({ open, projectId, current, onConnected, onCancel }: SourceConnectProps) {
  const { t } = useTranslation()
  const [form] = Form.useForm<ConnectValues>()
  const [busy, setBusy] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)

  useEffect(() => {
    if (!open) return
    form.setFieldsValue({
      repository: current ? `https://github.com/${current.owner}/${current.name}` : '',
      branch: current?.branch ?? '',
      token: '',
    })
  }, [open, current, form])

  async function submit(values: ConnectValues) {
    if (busy) return
    setBusy(true)
    setErrorKey(null)

    try {
      const status = await connectSource({
        projectId,
        repository: values.repository.trim(),
        branch: values.branch?.trim() || undefined,
        token: values.token.trim(),
      })
      setErrorKey(null)
      onConnected(status)
    } catch (error) {
      setErrorKey(getErrorKey(error))
    } finally {
      setBusy(false)
    }
  }

  const required = [{ required: true, whitespace: true, message: t('taskUi.required') }]

  return (
    <Dialog
      open={open}
      title={t(current ? 'sources.editConnection' : 'sources.connectTitle')}
      description={t('sources.connectDescription')}
      busy={busy}
      width={620}
      okText={t(current ? 'sources.saveConnection' : 'sources.connect')}
      cancelText={t('taskUi.cancel')}
      onOk={() => form.submit()}
      onCancel={() => { setErrorKey(null); onCancel() }}
      forceRender
    >
      <NoticeStack notices={[errorKey && { type: 'error', title: t(errorKey) }]} />

      <Form form={form} layout="vertical" requiredMark={false} disabled={busy} onFinish={values => { void submit(values) }}>
        <Form.Item name="repository" label={t('sources.repository')} rules={required} extra={t('sources.repositoryHint')}>
          <Input placeholder="https://github.com/kullanici/depo" autoComplete="off" />
        </Form.Item>

        <Form.Item name="branch" label={t('sources.branch')} extra={t('sources.branchHint')}>
          <Input placeholder="main" autoComplete="off" />
        </Form.Item>

        <Form.Item
          name="token"
          label={t('sources.token')}
          rules={required}
          extra={current?.tokenHint ? t('sources.tokenReenter', { hint: current.tokenHint }) : t('sources.tokenStored')}
        >
          <Input.Password placeholder="github_pat_…" autoComplete="new-password" />
        </Form.Item>
      </Form>

      <Alert
        type="info"
        showIcon
        title={t('sources.tokenHowTitle')}
        description={
          <ol className="source-connect__steps">
            <li>
              <Trans
                i18nKey="sources.tokenStep1"
                components={{ link: <a href="https://github.com/settings/personal-access-tokens/new" target="_blank" rel="noreferrer" /> }}
              />
            </li>
            <li>{t('sources.tokenStep2')}</li>
            <li>{t('sources.tokenStep3')}</li>
            <li>{t('sources.tokenStep4')}</li>
          </ol>
        }
      />
    </Dialog>
  )
}
