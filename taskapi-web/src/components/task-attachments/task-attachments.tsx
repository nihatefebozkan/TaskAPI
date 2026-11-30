import { useEffect, useRef, useState } from 'react'
import type { DragEvent } from 'react'
import { DeleteOutlined, DownloadOutlined, FileOutlined, FolderAddOutlined, PaperClipOutlined, UploadOutlined } from '@ant-design/icons'
import { Button, Popconfirm, Skeleton, Tooltip } from 'antd'
import { useTranslation } from 'react-i18next'
import type { TaskAttachment } from '../../types/comment'
import { useSessionCheck } from '../../context/use-session-check'
import { attachmentMaxBytes, deleteAttachment, downloadAttachment, getAttachments, uploadAttachment } from '../../utils/attachments'
import { getErrorKey } from '../../utils/errors'
import { formatBytes, fromDrop, fromFileList } from '../../utils/sources'
import type { SelectedFile } from '../../utils/sources'
import { createZip } from '../../utils/zip'
import NoticeStack from '../notice-stack/notice-stack'
import './styles/index.css'

type TaskAttachmentsProps = {
  taskId: number
  /** Kapalı projede ekler indirilir ama eklenemez/silinemez. */
  readOnly?: boolean
  formatDate: (value: string) => string
  reloadKey?: number
}

/** Görev ekleri: her uzantı, dosya başı 25 MB; sürükle-bırak ya da dosya seçerek yüklenir. */
export default function TaskAttachments({ taskId, readOnly = false, formatDate, reloadKey = 0 }: TaskAttachmentsProps) {
  const { t, i18n } = useTranslation()
  const sessionLost = useSessionCheck()
  const [items, setItems] = useState<TaskAttachment[] | null>(null)
  const [uploading, setUploading] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [dragging, setDragging] = useState(false)
  const [errorKey, setErrorKey] = useState<string | null>(null)
  const [skipped, setSkipped] = useState<string[]>([])
  const inputRef = useRef<HTMLInputElement>(null)
  const folderRef = useRef<HTMLInputElement>(null)
  const mounted = useRef(false)
  const running = useRef(false)

  const language = i18n.resolvedLanguage ?? 'tr'

  useEffect(() => {
    mounted.current = true
    return () => { mounted.current = false }
  }, [])

  useEffect(() => {
    const controller = new AbortController()

    getAttachments(taskId, controller.signal)
      .then(result => { if (mounted.current) setItems(result) })
      .catch(error => {
        if (controller.signal.aborted || !mounted.current || sessionLost()) return
        setItems(current => current ?? [])
        setErrorKey(getErrorKey(error))
      })

    return () => controller.abort()
  }, [taskId, reloadKey, sessionLost])

  // Klasörler tek ek olarak yüklenir: her üst klasör "klasör.zip" olur; tek tek dosyalar olduğu gibi kalır.
  async function packFolders(items: SelectedFile[]): Promise<File[]> {
    const loose: File[] = []
    const folders = new Map<string, SelectedFile[]>()

    for (const item of items) {
      const slash = item.path.indexOf('/')
      if (slash < 0) {
        loose.push(item.file)
        continue
      }
      const root = item.path.slice(0, slash)
      folders.set(root, [...(folders.get(root) ?? []), item])
    }

    const zipped: File[] = []
    for (const [root, entries] of folders) {
      setUploading(t('attachments.packing', { name: root }))
      const blob = await createZip(entries.map(entry => ({ path: entry.path, file: entry.file })))
      zipped.push(new File([blob], root + '.zip', { type: 'application/zip' }))
    }

    return [...loose, ...zipped]
  }

  // Dosyalar sırayla yüklenir; 25 MB'ı aşanlar, boş dosyalar ve boş klasörler gönderilmeden atlanır.
  async function upload(selection: SelectedFile[], emptyFolders: string[] = []) {
    if (running.current || (selection.length === 0 && emptyFolders.length === 0)) return

    running.current = true
    setBusy(true)
    setErrorKey(null)

    try {
      const files = await packFolders(selection)
      if (!mounted.current) return

      setSkipped([
        ...files.filter(file => file.size > attachmentMaxBytes).map(file => t('attachments.skippedLarge', { name: file.name })),
        ...files.filter(file => file.size === 0).map(file => t('attachments.skippedEmpty', { name: file.name })),
        ...emptyFolders.map(name => t('attachments.skippedEmptyFolder', { name })),
      ])

      for (const file of files.filter(item => item.size > 0 && item.size <= attachmentMaxBytes)) {
        setUploading(file.name)
        const created = await uploadAttachment(taskId, file)
        if (!mounted.current) return
        setItems(current => [created, ...(current ?? []).filter(item => item.id !== created.id)])
      }
    } catch (error) {
      if (!mounted.current || sessionLost()) return
      setErrorKey(getErrorKey(error))
    } finally {
      running.current = false
      if (mounted.current) {
        setBusy(false)
        setUploading(null)
      }
    }
  }

  async function remove(id: number) {
    if (running.current) return

    running.current = true
    setBusy(true)
    setErrorKey(null)

    try {
      await deleteAttachment(id)
      if (!mounted.current) return
      setItems(current => (current ?? []).filter(item => item.id !== id))
    } catch (error) {
      if (!mounted.current || sessionLost()) return
      setErrorKey(getErrorKey(error))
    } finally {
      running.current = false
      if (mounted.current) setBusy(false)
    }
  }

  async function download(item: TaskAttachment) {
    try {
      await downloadAttachment(item)
    } catch {
      if (mounted.current && !sessionLost()) setErrorKey('attachments.downloadFailed')
    }
  }

  // Bırakılanlar arasında klasör varsa gezilir (node_modules, bin, obj gibi klasörler atlanır).
  async function onDrop(event: DragEvent<HTMLDivElement>) {
    event.preventDefault()
    setDragging(false)
    if (readOnly || busy) return

    const transfer = event.dataTransfer
    const droppedFolders = Array.from(transfer.items)
      .map(item => item.webkitGetAsEntry?.())
      .filter(entry => entry?.isDirectory)
      .map(entry => entry?.name ?? '')
    const { items } = await fromDrop(transfer)
    const emptyFolders = droppedFolders.filter(name => !items.some(item => item.path.startsWith(name + '/')))
    void upload(items, emptyFolders)
  }

  return (
    <section className="task-attachments">
      <div className="task-attachments__head">
        <h3 className="task-attachments__heading">
          <PaperClipOutlined aria-hidden="true" /> {t('attachments.title')}
          {items && items.length > 0 && <span className="task-attachments__count">{items.length}</span>}
        </h3>
        {!readOnly && (
          <span className="task-attachments__buttons">
            <Button size="small" icon={<UploadOutlined />} loading={busy && uploading !== null} disabled={busy} onClick={() => inputRef.current?.click()}>
              {t('attachments.add')}
            </Button>
            <Button size="small" icon={<FolderAddOutlined />} disabled={busy} onClick={() => folderRef.current?.click()}>
              {t('attachments.addFolder')}
            </Button>
          </span>
        )}
      </div>

      <input
        ref={inputRef}
        type="file"
        multiple
        hidden
        onChange={event => {
          const files = Array.from(event.target.files ?? [])
          event.target.value = ''
          void upload(files.map(file => ({ file, path: file.name })))
        }}
      />

      {/* Klasör seçimi: klasör tek zip eki olarak yüklenir. */}
      <input
        ref={folderRef}
        type="file"
        hidden
        {...{ webkitdirectory: '', directory: '' }}
        onChange={event => {
          const list = event.target.files
          event.target.value = ''
          if (list) void upload(fromFileList(list))
        }}
      />

      <NoticeStack
        notices={[
          errorKey && { type: 'error', title: t(errorKey) },
          skipped.length > 0 && {
            type: 'warning',
            title: t('attachments.skipped', { names: skipped.join(' · ') }),
            onClose: () => setSkipped([]),
          },
        ]}
      />

      {!readOnly && (
        <div
          className={'task-attachments__drop' + (dragging ? ' task-attachments__drop--active' : '') + (uploading ? '' : ' task-attachments__drop--idle')}
          onDragOver={event => { event.preventDefault(); if (!dragging) setDragging(true) }}
          onDragLeave={() => setDragging(false)}
          onDrop={onDrop}
        >
          {uploading
            ? t('attachments.uploading', { name: uploading })
            : t('attachments.dropHint')}
        </div>
      )}

      {items === null ? (
        <Skeleton active title={false} paragraph={{ rows: 2 }} />
      ) : items.length === 0 ? (
        readOnly && <p className="task-attachments__empty">{t('attachments.empty')}</p>
      ) : (
        <ul className="task-attachments__list">
          {items.map(item => (
            <li key={item.id} className="task-attachments__item">
              <FileOutlined className="task-attachments__icon" aria-hidden="true" />
              <div className="task-attachments__info">
                <button type="button" className="task-attachments__name" title={item.fileName} onClick={() => { void download(item) }}>
                  {item.fileName}
                </button>
                <span className="task-attachments__meta">
                  {formatBytes(item.size, language)} · {item.username} · {formatDate(item.createdAt)}
                </span>
              </div>
              <Tooltip title={t('attachments.download')}>
                <Button size="small" type="text" icon={<DownloadOutlined />} aria-label={t('attachments.download')} onClick={() => { void download(item) }} />
              </Tooltip>
              {item.canDelete && (
                <Popconfirm
                  title={t('attachments.confirmDelete', { name: item.fileName })}
                  okText={t('taskUi.delete')}
                  okButtonProps={{ danger: true }}
                  cancelText={t('taskUi.cancel')}
                  disabled={busy}
                  onConfirm={() => { void remove(item.id) }}
                >
                  <Button size="small" type="text" danger icon={<DeleteOutlined />} aria-label={t('taskUi.delete')} disabled={busy} />
                </Popconfirm>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
