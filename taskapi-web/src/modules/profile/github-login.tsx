import { useState } from 'react'
import { GithubOutlined } from '@ant-design/icons'
import { Button, Input } from 'antd'
import { useTranslation } from 'react-i18next'
import { NoticeStack } from '../../components'
import type { ProfileResponse } from '../../types/auth'
import { changeGitHubLogin } from '../../utils/auth'
import { getErrorKey } from '../../utils/errors'

type GitHubLoginProps = {
  profile: ProfileResponse
  onSaved: (profile: ProfileResponse) => void
}

/** Profil → GitHub kullanıcı adı: commit'ler bu adla kişiye bağlanır, kod katkıları istatistiğinde görünür. */
export default function GitHubLogin({ profile, onSaved }: GitHubLoginProps) {
  const { t } = useTranslation()
  const [value, setValue] = useState(profile.gitHubLogin ?? '')
  const [busy, setBusy] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [saved, setSaved] = useState(false)
  const changed = value.trim() !== (profile.gitHubLogin ?? '')

  async function save() {
    if (busy) return
    setBusy(true)
    setErrorKey(null)
    setSaved(false)

    try {
      const result = await changeGitHubLogin(value.trim())
      setValue(result.gitHubLogin ?? '')
      setSaved(true)
      onSaved(result)
    } catch (error) {
      setErrorKey(getErrorKey(error))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="profile__github">
      <label className="profile__github-label" htmlFor="github-login">
        <GithubOutlined aria-hidden="true" /> {t('profileGitHub.label')}
      </label>
      <div className="profile__github-row">
        <Input
          id="github-login"
          value={value}
          maxLength={60}
          placeholder={t('profileGitHub.placeholder')}
          autoComplete="off"
          disabled={busy}
          onChange={event => { setValue(event.target.value); setSaved(false) }}
          onPressEnter={() => { if (changed) void save() }}
        />
        <Button loading={busy} disabled={!changed} onClick={() => { void save() }}>{t('profileGitHub.save')}</Button>
      </div>
      <p className="profile__avatar-hint">{t('profileGitHub.hint')}</p>
      <NoticeStack notices={[
        errorKey && { type: 'error', title: t(errorKey) },
        saved && { type: 'success', title: t('profileGitHub.saved'), onClose: () => setSaved(false) },
      ]} />
    </div>
  )
}
