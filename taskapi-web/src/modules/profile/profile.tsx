import { useEffect, useRef, useState } from 'react'
import { CameraOutlined, DeleteOutlined } from '@ant-design/icons'
import { Button, Form, Input, Spin, Tag, Upload } from 'antd'
import { useAvatarUrl } from '../../context/avatar'
import { avatarMaxBytes, avatarTypes, deleteAvatar, invalidateAvatar, uploadAvatar } from '../../utils/avatar'
import { useTranslation } from 'react-i18next'
import { useAuth } from '../../context/auth-context'
import { usePermissions } from '../../context/permissions-context'
import { changePassword, getProfile, getSession } from '../../utils/auth'
import type { ProfileResponse } from '../../types/auth'
import { getErrorKey } from '../../utils/errors'
import NoticeStack from '../../components/notice-stack/notice-stack'
import Page from '../../components/page/page'
import Panel from '../../components/panel/panel'
import PasswordRules from '../../components/password-rules/password-rules'
import UserAvatar from '../../components/user-avatar/user-avatar'
import GitHubLogin from './github-login'
import { meetsPasswordRules } from '../../utils/password'
import './styles/index.css'

type PasswordFormValues = {
  currentPassword: string
  newPassword: string
  confirmNewPassword: string
}

/** Hesap sayfası (/profile); menüdeki "Profil" seçeneği açar. */
export default function Profile() {
  const { t } = useTranslation()
  const { handleSessionExpired } = useAuth()
  const { permissions } = usePermissions()
  const [passwordForm] = Form.useForm<PasswordFormValues>()
  const newPassword = Form.useWatch('newPassword', passwordForm) ?? ''
  const [loading, setLoading] = useState(false)
  const [failed, setFailed] = useState(false)
  const [profile, setProfile] = useState<ProfileResponse | null>(null)
  const [avatarBusy, setAvatarBusy] = useState(false)
  const [avatarError, setAvatarError] = useState<string | null>(null)
  const hasAvatar = useAvatarUrl(profile?.username) !== null
  const [saving, setSaving] = useState(false)
  const [passwordErrorKey, setPasswordErrorKey] = useState<string | null>(null)
  const [passwordChanged, setPasswordChanged] = useState(false)
  const request = useRef<AbortController | null>(null)
  const passwordRequest = useRef<AbortController | null>(null)

  useEffect(() => {
    return () => {
      request.current?.abort()
      passwordRequest.current?.abort()
    }
  }, [])

  // Sayfa her açıldığında hesap bilgisi yeniden okunur.
  useEffect(() => {
    const controller = new AbortController()
    request.current = controller

    async function load() {
      setLoading(true)
      setFailed(false)

      try {
        const result = await getProfile(controller.signal)
        if (!controller.signal.aborted) setProfile(result)
      } catch {
        if (controller.signal.aborted) return

        if (!getSession()) {
          handleSessionExpired()
          return
        }

        setFailed(true)
      } finally {
        if (!controller.signal.aborted) setLoading(false)
      }
    }

    void load()

    return () => controller.abort()
  }, [handleSessionExpired])

  async function submitPassword(values: PasswordFormValues) {
    passwordRequest.current?.abort()
    const controller = new AbortController()
    passwordRequest.current = controller

    setSaving(true)
    setPasswordErrorKey(null)
    setPasswordChanged(false)

    try {
      await changePassword(
        {
          currentPassword: values.currentPassword,
          newPassword: values.newPassword,
        },
        controller.signal,
      )

      if (!controller.signal.aborted) {
        passwordForm.resetFields()
        setPasswordChanged(true)
      }
    } catch (error) {
      if (controller.signal.aborted) return

      if (!getSession()) {
        handleSessionExpired()
        return
      }

      setPasswordErrorKey(getErrorKey(error, 'errors.passwordChangeConflict'))
    } finally {
      if (!controller.signal.aborted) {
        setSaving(false)
      }
    }
  }

  async function changeAvatar(file: File) {
    if (!profile) return
    if (!avatarTypes.includes(file.type)) { setAvatarError('profileAvatar.invalidType'); return }
    if (file.size > avatarMaxBytes) { setAvatarError('profileAvatar.tooLarge'); return }

    setAvatarBusy(true)
    setAvatarError(null)
    try {
      await uploadAvatar(file)
      invalidateAvatar(profile.username)
    } catch (error) {
      setAvatarError(getErrorKey(error))
    } finally {
      setAvatarBusy(false)
    }
  }

  async function removeAvatar() {
    if (!profile) return
    setAvatarBusy(true)
    setAvatarError(null)
    try {
      await deleteAvatar()
      invalidateAvatar(profile.username)
    } catch (error) {
      setAvatarError(getErrorKey(error))
    } finally {
      setAvatarBusy(false)
    }
  }

  return (
    <Page title={t('profile')} description={t('profileHint')} className="profile">
      <div className="profile__grid">
      <Panel>
        {loading && (
          <div className="profile__loading"><Spin /></div>
        )}

        <NoticeStack notices={[
          failed && { type: 'error', title: t('errors.unexpected') },
          avatarError && { type: 'error', title: t(avatarError), onClose: () => setAvatarError(null) },
        ]} />
        {profile && (
          <div className="profile__identity">
            <UserAvatar name={profile.username} size="xl" />
            <div className="profile__identity-text">
              <strong className="profile__name">{profile.username}</strong>
              {permissions && (
                <Tag className="profile__role" color={permissions.isAdmin ? 'gold' : 'default'}>
                  {t(permissions.isMainAdmin ? 'users.mainAdmin' : permissions.isAdmin ? 'users.admin' : 'account.member')}
                </Tag>
              )}
            </div>
            <div className="profile__avatar">
              <div className="profile__avatar-actions">
                <Upload
                  accept={avatarTypes.join(',')}
                  showUploadList={false}
                  disabled={avatarBusy}
                  beforeUpload={file => { void changeAvatar(file); return false }}
                >
                  <Button size="small" icon={<CameraOutlined />} loading={avatarBusy}>
                    {t('profileAvatar.upload')}
                  </Button>
                </Upload>
                {hasAvatar && (
                  <Button size="small" type="text" danger icon={<DeleteOutlined />} disabled={avatarBusy} onClick={() => { void removeAvatar() }}>
                    {t('profileAvatar.remove')}
                  </Button>
                )}
              </div>
              <p className="profile__avatar-hint">{t('profileAvatar.hint')}</p>
            </div>
          </div>
        )}

        {profile && <GitHubLogin key={profile.id} profile={profile} onSaved={setProfile} />}
      </Panel>

      <Panel title={t('changePassword')}>

        <NoticeStack
          inset
          notices={[
            passwordErrorKey && { type: 'error', title: t(passwordErrorKey) },
            passwordChanged && { type: 'success', title: t('passwordChanged'), onClose: () => setPasswordChanged(false) },
          ]}
        />

        <Form<PasswordFormValues>
          form={passwordForm}
          layout="vertical"
          disabled={saving}
          onFinish={submitPassword}
        >
          <Form.Item
            name="currentPassword"
            label={t('currentPassword')}
            rules={[
              {
                required: true,
                message: t('currentPasswordRequired'),
              },
            ]}
          >
            <Input.Password autoComplete="current-password" />
          </Form.Item>

          <Form.Item
            name="newPassword"
            label={t('newPassword')}
            rules={[
              {
                required: true,
                message: t('newPasswordRequired'),
              },
              {
                // Kurallar alanın altında canlı görünür; hata ancak alandan çıkınca yazar.
                validateTrigger: 'onBlur',
                validator: (_, value: string | undefined) =>
                  !value || meetsPasswordRules(value)
                    ? Promise.resolve()
                    : Promise.reject(new Error(t('errors.passwordRequirementsNotMet'))),
              },
            ]}
            validateTrigger={['onChange', 'onBlur']}
            extra={<PasswordRules value={newPassword} />}
          >
            <Input.Password autoComplete="new-password" />
          </Form.Item>

          <Form.Item
            name="confirmNewPassword"
            label={t('confirmNewPassword')}
            dependencies={['newPassword']}
            rules={[
              {
                required: true,
                message: t('confirmNewPasswordRequired'),
              },
              ({ getFieldValue }) => ({
                validator(_, value) {
                  if (!value || getFieldValue('newPassword') === value) {
                    return Promise.resolve()
                  }

                  return Promise.reject(new Error(t('passwordsDoNotMatch')))
                },
              }),
            ]}
          >
            <Input.Password autoComplete="new-password" />
          </Form.Item>

          <Button
            type="primary"
            htmlType="submit"
            loading={saving}
            block
          >
            {t('changePassword')}
          </Button>
        </Form>
      </Panel>
      </div>
    </Page>
  )
}