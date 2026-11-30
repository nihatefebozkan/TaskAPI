import { useEffect, useRef, useState } from 'react'
import type { DragEvent, InputHTMLAttributes } from 'react'
import {
  CheckOutlined, CloseOutlined, CloudUploadOutlined, DeleteOutlined, DiffOutlined, FileAddOutlined, FolderOpenOutlined, InboxOutlined,
} from '@ant-design/icons'
import { Alert, Button, Input, Progress, Segmented, Skeleton, Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import { Dialog, DiffViewer, NoticeStack, UserLabel } from '../../components'
import { SubmissionStatuses } from '../../types/source'
import type { Submission, SubmissionDiff, SubmissionList, SubmissionPlan } from '../../types/source'
import type { FolderGroup, PreparedFolder, SelectedFile } from '../../utils/sources'
import {
  approveSubmission, buildManifest, fromDrop, fromFileList, getSourceStatus, getSubmissionDiff, getSubmissions,
  groupFolders, prepareSubmission, rejectSubmission, submitTask,
} from '../../utils/sources'
import { formatDate } from '../../utils/date'
import { getErrorKey } from '../../utils/errors'

type TaskSubmissionProps = {
  taskId: number
  projectId: number
  /** Teslim, onay ya da ret görevin sütununu değiştirir; pano yenilenir. */
  onChanged: () => void
}

const folderInputProps = { webkitdirectory: '', directory: '' } as InputHTMLAttributes<HTMLInputElement>

const statusColors: Record<number, string> = {
  [SubmissionStatuses.Pending]: 'processing',
  [SubmissionStatuses.Approved]: 'success',
  [SubmissionStatuses.Rejected]: 'error',
}

const statusKeys: Record<number, string> = {
  [SubmissionStatuses.Pending]: 'submission.pending',
  [SubmissionStatuses.Approved]: 'submission.approved',
  [SubmissionStatuses.Rejected]: 'submission.rejected',
}

/** Görev detayı → Teslim: üye değişikliklerini gönderir; yönetici farkları görüp onaylar ya da reddeder. */
export default function TaskSubmission({ taskId, projectId, onChanged }: TaskSubmissionProps) {
  const { t, i18n } = useTranslation()
  const language = i18n.resolvedLanguage ?? 'tr'
  const [list, setList] = useState<SubmissionList | null>(null)
  const [reload, setReload] = useState(0)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [successKey, setSuccessKey] = useState<string | null>(null)

  // Teslim penceresi
  const [submitOpen, setSubmitOpen] = useState(false)
  const [note, setNote] = useState('')
  // folder: seçilen klasör projenin tam halidir (listede olmayan silinir); files: yalnız seçilen dosyalar eklenir/değişir.
  const [mode, setMode] = useState<'folder' | 'files' | null>(null)
  const [selection, setSelection] = useState<SelectedFile[]>([])
  const [groups, setGroups] = useState<FolderGroup[]>([])
  const [wholeProject, setWholeProject] = useState(false)
  const [knownPaths, setKnownPaths] = useState<string[]>([])
  const [dragging, setDragging] = useState(false)
  const [folder, setFolder] = useState<PreparedFolder | null>(null)
  const [plan, setPlan] = useState<SubmissionPlan | null>(null)
  const [hashing, setHashing] = useState<{ done: number; total: number } | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [submitError, setSubmitError] = useState<string | null>(null)
  const folderInput = useRef<HTMLInputElement>(null)
  const fileInput = useRef<HTMLInputElement>(null)

  // Değişiklikler penceresi
  const [viewing, setViewing] = useState<Submission | null>(null)
  const [diff, setDiff] = useState<SubmissionDiff | null>(null)
  const [reviewNote, setReviewNote] = useState('')
  const [reviewing, setReviewing] = useState(false)
  const [reviewError, setReviewError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    getSubmissions(taskId, controller.signal)
      .then(setList)
      .catch(error => { if (!controller.signal.aborted) setErrorKey(getErrorKey(error)) })
    return () => controller.abort()
  }, [taskId, reload])

  useEffect(() => {
    if (!viewing) return
    const controller = new AbortController()
    getSubmissionDiff(viewing.id, controller.signal)
      .then(setDiff)
      .catch(error => { if (!controller.signal.aborted) setReviewError(getErrorKey(error)) })
    return () => controller.abort()
  }, [viewing])

  if (!list) return errorKey ? <NoticeStack notices={[{ type: 'error', title: t(errorKey) }]} /> : <Skeleton active paragraph={{ rows: 2 }} />
  if (!list.hasSource) return null

  function openSubmit() {
    setNote('')
    setMode(null)
    setSelection([])
    setGroups([])
    setWholeProject(false)
    setFolder(null)
    setPlan(null)
    setHashing(null)
    setSubmitError(null)
    setSubmitOpen(true)
    // Tek dosya seçilince projedeki yerini önermek için dosya listesi.
    getSourceStatus(projectId).then(status => setKnownPaths(status.files.map(file => file.path))).catch(() => setKnownPaths([]))
  }

  // Aynı adda projede tek dosya varsa onun yolu önerilir; yoksa kökte.
  function suggestPath(name: string) {
    const matches = knownPaths.filter(path => path === name || path.endsWith('/' + name))
    return matches.length === 1 ? matches[0] : name
  }

  function resetPlan() {
    setFolder(null)
    setPlan(null)
    setSubmitError(null)
  }

  // Klasör projenin tamamı olabilir ya da yalnız bir alt klasör: yalnız o klasörün içi güncellenir, diğerlerine dokunulmaz.
  function takeFolder(items: SelectedFile[]) {
    resetPlan()
    const detected = groupFolders(items, knownPaths)
    setMode('folder')
    setGroups(detected.groups)
    setWholeProject(detected.wholeProject)
    setSelection(items)
  }

  // Sunucuya gidecek yollar ve kapsam: tamamı → kökten yollar, kısmi → hedef klasör + iç yol.
  function folderPayload(): { items: SelectedFile[]; partial: boolean; scopes: string[] } {
    if (mode === 'files') return { items: selection, partial: true, scopes: [] }
    if (wholeProject && groups.length === 1) return { items: groups[0].items, partial: false, scopes: [] }

    const scopes = groups.map(group => group.target.trim().replace(/^\/+|\/+$/g, ''))
    const items = groups.flatMap((group, index) =>
      group.items.map(item => ({ file: item.file, path: scopes[index] ? `${scopes[index]}/${item.path}` : item.path })))
    return { items, partial: true, scopes: scopes.filter(Boolean) }
  }

  function addFiles(items: SelectedFile[]) {
    resetPlan()
    setMode('files')
    setSelection(current => {
      const base = mode === 'files' ? current : []
      const added = items.map(item => ({ file: item.file, path: suggestPath(item.file.name) }))
      const byPath = new Map([...base, ...added].map(item => [item.path, item]))
      return [...byPath.values()]
    })
  }

  function pick(list: FileList | null, kind: 'folder' | 'files') {
    if (folderInput.current) folderInput.current.value = ''
    if (fileInput.current) fileInput.current.value = ''
    if (!list || list.length === 0) return
    if (kind === 'folder') takeFolder(fromFileList(list))
    else addFiles(Array.from(list).map(file => ({ file, path: file.name })))
  }

  async function drop(event: DragEvent<HTMLDivElement>) {
    event.preventDefault()
    setDragging(false)
    try {
      const { items, hasFolder } = await fromDrop(event.dataTransfer)
      if (items.length === 0) return
      if (hasFolder) takeFolder(items)
      else addFiles(items)
    } catch {
      setSubmitError('submission.dropFailed')
    }
  }

  async function calculate() {
    const payload = folderPayload()
    if (payload.items.length === 0) return
    setSubmitError(null)
    setPlan(null)
    setHashing({ done: 0, total: payload.items.length })

    try {
      const prepared = await buildManifest(payload.items, (done, total) => setHashing({ done, total }))
      const result = await prepareSubmission(taskId, prepared.manifest, payload.partial, payload.scopes)
      setFolder(prepared)
      setPlan(result)
    } catch (error) {
      setSubmitError(getErrorKey(error))
    } finally {
      setHashing(null)
    }
  }

  async function submit() {
    if (!folder || !plan) return
    setSubmitting(true)
    setSubmitError(null)

    try {
      const payload = folderPayload()
      await submitTask(taskId, note.trim(), folder, plan.needed, payload.partial, payload.scopes)
      setSubmitOpen(false)
      setSuccessKey('submission.sent')
      setReload(current => current + 1)
      onChanged()
    } catch (error) {
      setSubmitError(getErrorKey(error))
    } finally {
      setSubmitting(false)
    }
  }

  function openDiff(submission: Submission) {
    setDiff(null)
    setReviewNote('')
    setReviewError(null)
    setViewing(submission)
  }

  async function review(approve: boolean) {
    if (!viewing) return
    if (!approve && !reviewNote.trim()) {
      setReviewError('submission.rejectNoteRequired')
      return
    }

    setReviewing(true)
    setReviewError(null)
    try {
      if (approve) await approveSubmission(viewing.id, reviewNote.trim())
      else await rejectSubmission(viewing.id, reviewNote.trim())
      setViewing(null)
      setSuccessKey(approve ? 'submission.approvedDone' : 'submission.rejectedDone')
      setReload(current => current + 1)
      onChanged()
    } catch (error) {
      setReviewError(getErrorKey(error))
    } finally {
      setReviewing(false)
    }
  }

  const changedCount = plan ? plan.needed.length + plan.deleted.length : 0

  return (
    <section className="task-submission">
      <div className="task-submission__head">
        <h3 className="task-detail__heading">{t('submission.title')}</h3>
        {list.canSubmit && (
          <Button size="small" type="primary" icon={<CloudUploadOutlined />} onClick={openSubmit}>
            {t('submission.send')}
          </Button>
        )}
      </div>

      <NoticeStack notices={[
        errorKey && { type: 'error', title: t(errorKey) },
        successKey && { type: 'success', title: t(successKey), onClose: () => setSuccessKey(null) },
      ]} />

      {list.items.length === 0 ? (
        <p className="task-detail__muted">{t('submission.none')}</p>
      ) : (
        <ul className="task-submission__list">
          {list.items.map(item => (
            <li key={item.id} className="task-submission__item">
              <div className="task-submission__meta">
                <Tag color={statusColors[item.status]}>{t(statusKeys[item.status])}</Tag>
                <UserLabel name={item.username} />
                <span className="task-detail__muted">{formatDate(item.createdAt, language)}</span>
                <span className="task-detail__muted">{t('submission.files', { count: item.changedFiles })}</span>
              </div>
              <p className="task-submission__note">{item.note}</p>
              {item.reviewNote && (
                <p className="task-submission__review">
                  <strong>{item.reviewedByUsername}:</strong> {item.reviewNote}
                </p>
              )}
              <Button size="small" icon={<DiffOutlined />} onClick={() => openDiff(item)}>
                {t(list.canReview && item.status === SubmissionStatuses.Pending ? 'submission.review' : 'submission.viewChanges')}
              </Button>
            </li>
          ))}
        </ul>
      )}

      <Dialog
        open={submitOpen}
        title={t('submission.send')}
        description={t('submission.sendHint')}
        busy={submitting}
        okText={t('submission.sendConfirm')}
        okDisabled={!plan || changedCount === 0 || !note.trim() || submitting}
        onOk={() => { void submit() }}
        onCancel={() => setSubmitOpen(false)}
      >
        <input ref={folderInput} type="file" multiple hidden {...folderInputProps} onChange={event => pick(event.target.files, 'folder')} />
        <input ref={fileInput} type="file" multiple hidden onChange={event => pick(event.target.files, 'files')} />

        <NoticeStack inset notices={[submitError && { type: 'error', title: t(submitError) }]} />
        {!list.isSynced && <Alert type="warning" showIcon title={t('submission.syncFirst')} />}

        <div className="task-submission__form">
          <label className="task-submission__field">
            <span>{t('submission.note')}</span>
            <Input.TextArea rows={3} maxLength={2000} showCount value={note} onChange={event => setNote(event.target.value)} />
          </label>

          <div
            className={'task-submission__drop' + (dragging ? ' task-submission__drop--active' : '')}
            onDragOver={event => { event.preventDefault(); setDragging(true) }}
            onDragLeave={() => setDragging(false)}
            onDrop={event => { void drop(event) }}
          >
            <InboxOutlined className="task-submission__drop-icon" aria-hidden="true" />
            <span>{t('submission.dropHint')}</span>
            <span className="task-submission__drop-actions">
              <Button icon={<FolderOpenOutlined />} disabled={hashing !== null || submitting} onClick={() => folderInput.current?.click()}>
                {t('submission.chooseFolder')}
              </Button>
              <Button icon={<FileAddOutlined />} disabled={hashing !== null || submitting} onClick={() => fileInput.current?.click()}>
                {t('submission.chooseFiles')}
              </Button>
            </span>
          </div>

          {mode === 'folder' && (
            <div className="task-submission__picked">
              <div className="task-submission__folder-head">
                <strong>{t('submission.folderSelected', { count: selection.length })}</strong>
                <Button size="small" type="text" onClick={() => { resetPlan(); setMode(null); setSelection([]); setGroups([]) }}>
                  {t('submission.clear')}
                </Button>
              </div>

              {groups.length === 1 && (
                <Segmented<'scoped' | 'whole'>
                  value={wholeProject ? 'whole' : 'scoped'}
                  onChange={value => { resetPlan(); setWholeProject(value === 'whole') }}
                  options={[
                    { value: 'scoped', label: t('submission.scopeFolder') },
                    { value: 'whole', label: t('submission.scopeWhole') },
                  ]}
                />
              )}

              {wholeProject && groups.length === 1 ? (
                <p className="task-detail__muted">{t('submission.folderModeHint')}</p>
              ) : (
                <>
                  <p className="task-detail__muted">{t('submission.scopedHint')}</p>
                  <ul>
                    {groups.map((group, index) => (
                      <li key={group.root}>
                        <span className="task-submission__root">{group.root}/ →</span>
                        <Input
                          size="small"
                          value={group.target}
                          aria-label={t('submission.targetFolder')}
                          placeholder={t('submission.targetFolder')}
                          onChange={event => {
                            const target = event.target.value
                            resetPlan()
                            setGroups(current => current.map((entry, position) => (position === index ? { ...entry, target } : entry)))
                          }}
                        />
                        <span className="task-detail__muted">{t('submission.files', { count: group.items.length })}</span>
                      </li>
                    ))}
                  </ul>
                </>
              )}
            </div>
          )}

          {mode === 'files' && (
            <div className="task-submission__picked">
              <p className="task-detail__muted">{t('submission.filesModeHint')}</p>
              <ul>
                {selection.map((item, index) => (
                  <li key={index}>
                    <Input
                      size="small"
                      value={item.path}
                      aria-label={t('submission.targetPath')}
                      onChange={event => {
                        const path = event.target.value
                        resetPlan()
                        setSelection(current => current.map((entry, position) => (position === index ? { ...entry, path } : entry)))
                      }}
                    />
                    <Button
                      size="small"
                      type="text"
                      danger
                      icon={<DeleteOutlined />}
                      aria-label={t('submission.removeFile')}
                      onClick={() => { resetPlan(); setSelection(current => current.filter((_, position) => position !== index)) }}
                    />
                  </li>
                ))}
              </ul>
            </div>
          )}

          {selection.length > 0 && !plan && (
            <Button type="dashed" loading={hashing !== null} disabled={submitting} onClick={() => { void calculate() }}>
              {t('submission.calculate')}
            </Button>
          )}

          {hashing && (
            <Progress percent={Math.round((hashing.done / Math.max(hashing.total, 1)) * 100)} format={() => `${hashing.done}/${hashing.total}`} />
          )}

          {plan && (
            changedCount === 0 ? (
              <Alert type="info" showIcon title={t('submission.noChanges')} />
            ) : (
              <div className="task-submission__plan">
                <Tag color="success">{t('submission.added', { count: plan.added.length })}</Tag>
                <Tag color="processing">{t('submission.modified', { count: plan.needed.length - plan.added.length })}</Tag>
                <Tag color="error">{t('submission.deleted', { count: plan.deleted.length })}</Tag>
                <span className="task-detail__muted">{t('submission.unchanged', { count: plan.unchanged })}</span>
                <p className="task-detail__muted">{t('submission.uploadHint', { count: plan.needed.length })}</p>
              </div>
            )
          )}
        </div>
      </Dialog>

      <Dialog
        open={viewing !== null}
        width={1100}
        title={t('submission.changesTitle')}
        description={viewing ? `${viewing.username} · ${formatDate(viewing.createdAt, language)}` : undefined}
        footer={null}
        onCancel={() => setViewing(null)}
      >
        <NoticeStack inset notices={[reviewError && { type: 'error', title: t(reviewError) }]} />
        {viewing && <p className="task-submission__note">{viewing.note}</p>}

        {diff ? <DiffViewer patch={diff.patch} files={diff.files} truncated={diff.truncated} /> : <Skeleton active paragraph={{ rows: 8 }} />}

        {viewing && list.canReview && viewing.status === SubmissionStatuses.Pending && (
          <div className="task-submission__review-bar">
            <Input.TextArea
              rows={2}
              maxLength={1000}
              placeholder={t('submission.reviewNote')}
              value={reviewNote}
              onChange={event => setReviewNote(event.target.value)}
            />
            <div className="task-submission__review-actions">
              <Button danger icon={<CloseOutlined />} disabled={reviewing} onClick={() => { void review(false) }}>
                {t('submission.reject')}
              </Button>
              <Button type="primary" icon={<CheckOutlined />} loading={reviewing} onClick={() => { void review(true) }}>
                {t('submission.approve')}
              </Button>
            </div>
            <p className="task-detail__muted">{t('submission.approveHint')}</p>
          </div>
        )}
      </Dialog>
    </section>
  )
}
