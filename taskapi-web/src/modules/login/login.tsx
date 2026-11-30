import { useState } from 'react'
import { LockOutlined, UserOutlined, WarningOutlined } from '@ant-design/icons'
import { Button, Form, Input, Segmented } from 'antd'
import { useTranslation } from 'react-i18next'
import { login, register } from '../../utils/auth'
import { getErrorKey } from '../../utils/errors'
import { BrandLogo, NoticeStack, PasswordRules } from '../../components'
import { meetsPasswordRules } from '../../utils/password'
import { useDocumentTitle } from '../../common/document-title'
import './styles/index.css'

type AuthPageProps = {
  onAuthenticated: () => void
}

type FormValues = {
  username: string
  password: string
}

const authStatusKeys = {
  401: 'errors.unauthorized',
  409: 'errors.conflict',
}

export default function AuthPage({
  onAuthenticated,
}: AuthPageProps) {
  const { t } = useTranslation()
  const [form] = Form.useForm<FormValues>()
  const [mode, setMode] = useState<'login' | 'register'>('login')
  const [loading, setLoading] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [registered, setRegistered] = useState(false)
  const [capsLock, setCapsLock] = useState(false)
  const password = Form.useWatch('password', form) ?? ''
  useDocumentTitle(t(mode === 'register' ? 'register' : 'login'))

  async function submit(values: FormValues) {
    setLoading(true)
    setErrorKey(null)
    setRegistered(false)

    try {
      if (mode === 'register') {
        await register(values)

        form.setFieldValue('password', '')
        setMode('login')
        setRegistered(true)
      } else {
        await login(values)

        form.resetFields()
        onAuthenticated()
      }
    } catch (error) {
      setErrorKey(getErrorKey(error, 'errors.conflict', authStatusKeys))
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="login">
      <section className="login__card">
        <div className="login__brand">
          <BrandLogo size="lg" />
          <h1 className="login__title">
            {t(mode === 'register' ? 'registerTitle' : 'loginTitle')}
          </h1>
          <p className="login__subtitle">{t(mode === 'register' ? 'registerSubtitle' : 'welcome')}</p>
        </div>

        <Segmented<'login' | 'register'>
          block
          value={mode}
          disabled={loading}
          options={[
            { value: 'login', label: t('login') },
            { value: 'register', label: t('register') },
          ]}
          onChange={(value) => {
            setMode(value)
            setErrorKey(null)
            setRegistered(false)
            form.resetFields()
          }}
        />

        <NoticeStack
          notices={[
            errorKey && { type: 'error', title: t(errorKey) },
            registered && { type: 'success', title: t('registerSuccess') },
          ]}
        />

        <Form<FormValues>
          form={form}
          layout="vertical"
          disabled={loading}
          onFinish={submit}
        >
          <Form.Item
            name="username"
            label={t('username')}
            rules={[
              {
                required: true,
                message: t('usernameRequired'),
              },
            ]}
          >
            <Input
              autoComplete="username"
              size="large"
              prefix={<UserOutlined className="login__icon" />}
            />
          </Form.Item>

          <Form.Item
            name="password"
            label={t('password')}
            rules={[
              {
                required: true,
                message: t('passwordRequired'),
              },
              ...(mode === 'register' ? [{
                // Kurallar alanın altında canlı görünür; hata ancak alandan çıkınca yazar.
                validateTrigger: 'onBlur',
                validator: (_: unknown, value: string | undefined) =>
                  !value || meetsPasswordRules(value)
                    ? Promise.resolve()
                    : Promise.reject(new Error(t('errors.passwordRequirementsNotMet'))),
              }] : []),
            ]}
            validateTrigger={['onChange', 'onBlur']}
            extra={(capsLock || mode === 'register') && (
              <>
                {capsLock && (
                  <p className="login__caps" role="status">
                    <WarningOutlined aria-hidden="true" /> {t('capsLockOn')}
                  </p>
                )}
                {mode === 'register' && <PasswordRules value={password} />}
              </>
            )}
          >
            <Input.Password
              autoComplete={
                mode === 'register'
                  ? 'new-password'
                  : 'current-password'
              }
              size="large"
              prefix={<LockOutlined className="login__icon" />}
              onKeyDown={event => setCapsLock(event.getModifierState('CapsLock'))}
              onKeyUp={event => setCapsLock(event.getModifierState('CapsLock'))}
              onBlur={() => setCapsLock(false)}
            />
          </Form.Item>

          <Button
            type="primary"
            htmlType="submit"
            loading={loading}
            size="large"
            block
          >
            {t(mode === 'register' ? 'register' : 'login')}
          </Button>
        </Form>
      </section>
    </div>
  )
}