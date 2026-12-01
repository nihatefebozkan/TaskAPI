import { useEffect, useRef, useState } from 'react'
import { BranchesOutlined } from '@ant-design/icons'
import { Button } from 'antd'
import { useTranslation } from 'react-i18next'
import { Dialog, NoticeStack } from '../../components'
import type { SourceUpdates } from '../../types/source'
import { getErrorKey } from '../../utils/errors'
import { acknowledgeSource, getSourceUpdates } from '../../utils/sources'
import SourceCommandList from './source-commands'
import SourceCommitList from './source-commit-list'

type SourceUpdateNoticeProps = {
  projectId: number
  /** Proje değişince (SignalR) yeniden sorulur; yeni push gelirse pencere hemen açılır. */
  reloadKey: number
  onOpenSources: () => void
  onAcknowledged: () => void
}

const shownCommits = 5

/**
 * Proje açılır açılmaz: GitHub'a kullanıcının henüz almadığı commit'ler geldiyse uyarı penceresi.
 * "Güncellemeyi aldım" denene kadar proje her açıldığında tekrar çıkar; "Daha sonra" yalnız bu açılış için kapatır.
 */
export default function SourceUpdateNotice({ projectId, reloadKey, onOpenSources, onAcknowledged }: SourceUpdateNoticeProps) {
  const { t } = useTranslation()
  const [updates, setUpdates] = useState<SourceUpdates | null>(null)
  const [dismissedHead, setDismissedHead] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const mounted = useRef(true)

  useEffect(() => {
    mounted.current = true
    const controller = new AbortController()

    // Uyarı ikincil bilgidir: sorulamazsa sayfa bozulmaz, sessizce geçilir.
    getSourceUpdates(projectId, controller.signal)
      .then(setUpdates)
      .catch(() => {})

    return () => {
      mounted.current = false
      controller.abort()
    }
  }, [projectId, reloadKey])

  async function acknowledge() {
    if (busy) return
    setBusy(true)
    setErrorKey(null)

    try {
      const result = await acknowledgeSource(projectId)
      if (!mounted.current) return
      setUpdates(result)
      onAcknowledged()
    } catch (error) {
      if (mounted.current) setErrorKey(getErrorKey(error))
    } finally {
      if (mounted.current) setBusy(false)
    }
  }

  const open = !!updates && updates.isConnected && !updates.isUpToDate && !!updates.headCommit && dismissedHead !== updates.headCommit
  if (!updates || !updates.headCommit) return null

  const hidden = Math.max(0, updates.missingCount - Math.min(updates.commits.length, shownCommits))

  return (
    <Dialog
      open={open}
      title={<span className="source-notice__title"><BranchesOutlined /> {t(updates.neverSynced ? 'sources.noticeFirstTitle' : 'sources.noticeTitle')}</span>}
      description={updates.neverSynced
        ? t('sources.noticeFirstDescription', { branch: updates.branch })
        : t('sources.noticeDescription', { count: updates.missingCount, branch: updates.branch })}
      busy={busy}
      width={620}
      footer={
        <div className="source-notice__footer">
          <Button onClick={() => { setDismissedHead(updates.headCommit); onOpenSources() }}>{t('sources.noticeOpenSources')}</Button>
          <span className="source-notice__spacer" />
          <Button onClick={() => setDismissedHead(updates.headCommit)} disabled={busy}>{t('sources.noticeLater')}</Button>
          <Button type="primary" loading={busy} onClick={() => { void acknowledge() }}>{t('sources.acknowledge')}</Button>
        </div>
      }
      onCancel={() => setDismissedHead(updates.headCommit)}
    >
      <NoticeStack notices={[errorKey && { type: 'error', title: t(errorKey) }]} />

      {updates.commits.length > 0 && (
        <>
          <SourceCommitList compact commits={updates.commits.slice(0, shownCommits)} />
          {hidden > 0 && <p className="source-notice__more">{t('sources.noticeMore', { count: hidden })}</p>}
        </>
      )}

      {updates.cloneUrl && updates.branch && (
        <SourceCommandList cloneUrl={updates.cloneUrl} branch={updates.branch} showClone={updates.neverSynced} />
      )}

      <p className="source-notice__hint">{t('sources.noticeHint')}</p>
    </Dialog>
  )
}
