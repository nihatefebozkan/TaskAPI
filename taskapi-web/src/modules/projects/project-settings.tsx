import { useRef, useState } from 'react'
import { LockOutlined, ProjectOutlined, SettingOutlined, TagsOutlined, UnlockOutlined } from '@ant-design/icons'
import { Alert, Button, Popconfirm, Tabs } from 'antd'
import { useTranslation } from 'react-i18next'
import type { ProjectItem } from '../../types/project'
import { useSessionCheck } from '../../context/use-session-check'
import { formatDate, parseDate } from '../../utils/date'
import { getErrorKey } from '../../utils/errors'
import { closeProject, reopenProject } from '../../utils/projects'
import { Dialog, NoticeStack } from '../../components'
import ProjectEditor from './project-editor'
import ProjectColumns from './project-columns'
import ProjectLabels from './project-labels'
import './styles/index.css'

type ProjectSettingsProps = {
  project: ProjectItem
  onClose: () => void
  /** Proje bilgisi ya da üyeler değişti; pano yeniden yüklenir. */
  onChanged: () => void
}

/** Panodan açılan proje ayarları (yalnız yönetici): genel bilgiler ve pano sütunları. Üyeler proje sayfasının sekmesinde. */
export default function ProjectSettings({ project, onClose, onChanged }: ProjectSettingsProps) {
  const { t, i18n } = useTranslation()
  const sessionLost = useSessionCheck()
  const [tab, setTab] = useState('general')
  const [successKey, setSuccessKey] = useState<string | null>(null)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const running = useRef(false)

  const language = i18n.resolvedLanguage ?? 'tr'
  const manuallyClosed = project.closedAt !== null && project.closedAt !== undefined

  // Elle kapat / yeniden aç: proje bilgisi değişir, pano yeniden yüklenir.
  async function toggleClosed() {
    if (running.current) return

    running.current = true
    setBusy(true)
    setErrorKey(null)
    setSuccessKey(null)

    try {
      if (manuallyClosed) {
        await reopenProject(project.id)
        const dateExpired = parseDate(project.endDate).getTime() < Date.now()
        setSuccessKey(dateExpired ? 'projects.reopenedExpired' : 'projects.reopened')
      } else {
        await closeProject(project.id)
        setSuccessKey('projects.closedManually')
      }
      onChanged()
    } catch (error) {
      if (sessionLost()) return
      setErrorKey(getErrorKey(error, 'errors.projectsChanged'))
    } finally {
      running.current = false
      setBusy(false)
    }
  }

  // Kişisel proje kapatılmaz; tarihi geçmiş (elle kapatılmamış) proje bitiş tarihi uzatılarak açılır.
  const statusSection = !project.isPersonal && (
    <section className="project-settings__status">
      <div className="project-settings__status-head">
        <strong>{t('projects.status')}</strong>
        {(manuallyClosed || !project.isClosed) && (
          <Popconfirm
            title={t(manuallyClosed ? 'projects.confirmReopen' : 'projects.confirmClose')}
            description={manuallyClosed ? undefined : t('projects.closeHint')}
            okText={t(manuallyClosed ? 'projects.reopen' : 'projects.close')}
            okButtonProps={{ danger: !manuallyClosed }}
            cancelText={t('taskUi.cancel')}
            disabled={busy}
            onConfirm={() => { void toggleClosed() }}
          >
            <Button
              danger={!manuallyClosed}
              icon={manuallyClosed ? <UnlockOutlined /> : <LockOutlined />}
              loading={busy}
            >
              {t(manuallyClosed ? 'projects.reopen' : 'projects.close')}
            </Button>
          </Popconfirm>
        )}
      </div>

      {manuallyClosed ? (
        <Alert
          type="warning"
          showIcon
          title={t('projects.closedOn', { date: formatDate(project.closedAt ?? '', language) })}
          description={t('projects.closedManuallyHint')}
        />
      ) : project.isClosed ? (
        <Alert type="info" showIcon title={t('projects.closedByDateHint')} />
      ) : (
        <p className="project-settings__status-text">{t('projects.openHint')}</p>
      )}
    </section>
  )

  const items = [
    ...(project.canManage ? [{
      key: 'general',
      label: <span><SettingOutlined /> {t('projects.settingsGeneral')}</span>,
      children: (
        <>
          <ProjectEditor
            embedded
            projectId={project.id}
            onSaved={key => {
              setSuccessKey(key)
              onChanged()
            }}
          />
          {statusSection}
        </>
      ),
    }] : []),
    ...(project.canManage ? [{
      key: 'board',
      label: <span><ProjectOutlined /> {t('projects.settingsBoard')}</span>,
      children: <ProjectColumns project={project} onChanged={onChanged} />,
    }] : []),
    ...(project.canManage ? [{
      key: 'labels',
      label: <span><TagsOutlined /> {t('labels.title')}</span>,
      children: <ProjectLabels project={project} onChanged={onChanged} />,
    }] : []),
  ]

  return (
    <Dialog
      open
      width={760}
      title={t('projects.settings')}
      description={project.name ?? undefined}
      footer={null}
      onCancel={onClose}
    >
      <NoticeStack
        inset
        notices={[
          errorKey && { type: 'error', title: t(errorKey) },
          successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
        ]}
      />

      <Tabs className="project-settings__tabs" activeKey={tab} onChange={setTab} items={items} />
    </Dialog>
  )
}
