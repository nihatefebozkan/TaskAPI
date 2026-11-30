import { useEffect, useState } from 'react'
import { Button, Input, Popconfirm, Skeleton } from 'antd'
import { useTranslation } from 'react-i18next'
import type { TaskComment } from '../../types/comment'
import { useAsyncAction } from '../../context/use-async-action'
import { addComment, deleteComment, getComments, updateComment } from '../../utils/comments'
import { getErrorKey } from '../../utils/errors'
import NoticeStack from '../notice-stack/notice-stack'
import UserAvatar from '../user-avatar/user-avatar'
import './styles/index.css'

type TaskCommentsProps = {
  taskId: number
  /** Kapalı projede yorumlar okunur, yazılamaz. */
  readOnly?: boolean
  formatDate: (value: string) => string
  /** Değişince (ör. başkası yorum yazdı) liste yeniden yüklenir. */
  reloadKey?: number
}

const maxLength = 2000

/** Görev detayındaki yorumlar: yaz, kendi yorumunu düzenle/sil; yönetici herkesinkini siler. */
export default function TaskComments({ taskId, readOnly = false, formatDate, reloadKey = 0 }: TaskCommentsProps) {
  const { t } = useTranslation()
  const { busy, errorKey, setErrorKey, run: runAction, mounted, sessionLost } = useAsyncAction()
  const [comments, setComments] = useState<TaskComment[] | null>(null)
  const [draft, setDraft] = useState('')
  const [editingId, setEditingId] = useState<number | null>(null)
  const [editText, setEditText] = useState('')

  useEffect(() => {
    const controller = new AbortController()

    getComments(taskId, controller.signal)
      .then(result => { if (mounted.current) setComments(result) })
      .catch(error => {
        if (controller.signal.aborted || !mounted.current || sessionLost()) return
        setComments(current => current ?? [])
        setErrorKey(getErrorKey(error))
      })

    return () => controller.abort()
  }, [taskId, reloadKey, sessionLost, mounted, setErrorKey])

  // Ortak işlem kancası: tek seferde bir işlem, hata ve oturum denetimi.
  function run(action: () => Promise<void>) {
    return runAction(action)
  }

  function send() {
    const body = draft.trim()
    if (!body) return

    return run(async () => {
      const created = await addComment(taskId, body)
      if (!mounted.current) return

      setComments(current => [...(current ?? []).filter(item => item.id !== created.id), created])
      setDraft('')
    })
  }

  function saveEdit(id: number) {
    const body = editText.trim()
    if (!body) return

    return run(async () => {
      const updated = await updateComment(id, body)
      if (!mounted.current) return

      setComments(current => (current ?? []).map(item => item.id === id ? updated : item))
      setEditingId(null)
    })
  }

  function remove(id: number) {
    return run(async () => {
      await deleteComment(id)
      if (!mounted.current) return

      setComments(current => (current ?? []).filter(item => item.id !== id))
    })
  }

  return (
    <section className="task-comments">
      <h3 className="task-comments__heading">
        {t('comments.title')}
        {comments && comments.length > 0 && <span className="task-comments__count">{comments.length}</span>}
      </h3>

      <NoticeStack notices={[errorKey && { type: 'error', title: t(errorKey) }]} />

      {!readOnly && (
        <div className="task-comments__composer">
          <Input.TextArea
            value={draft}
            maxLength={maxLength}
            autoSize={{ minRows: 2, maxRows: 8 }}
            placeholder={t('comments.placeholder')}
            aria-label={t('comments.placeholder')}
            disabled={busy}
            onChange={event => setDraft(event.target.value)}
            onKeyDown={event => {
              // Ctrl/Cmd + Enter gönderir.
              if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
                event.preventDefault()
                void send()
              }
            }}
          />
          <div className="task-comments__composer-actions">
            <span className="task-comments__hint">{t('comments.sendHint')}</span>
            <Button type="primary" size="small" disabled={busy || !draft.trim()} onClick={() => { void send() }}>
              {t('comments.send')}
            </Button>
          </div>
        </div>
      )}

      {comments === null ? (
        <Skeleton active avatar title={false} paragraph={{ rows: 2 }} />
      ) : comments.length === 0 ? (
        <p className="task-comments__empty">{t('comments.empty')}</p>
      ) : (
        <ol className="task-comments__list">
          {comments.map(comment => (
            <li key={comment.id} className="task-comments__item">
              <UserAvatar name={comment.username} size="sm" />
              <div className="task-comments__body">
                <div className="task-comments__meta">
                  <strong>{comment.username}</strong>
                  <time dateTime={comment.createdAt}>{formatDate(comment.createdAt)}</time>
                  {comment.updatedAt && (
                    <span className="task-comments__edited" title={formatDate(comment.updatedAt)}>
                      {t('comments.edited')}
                    </span>
                  )}
                </div>

                {editingId === comment.id ? (
                  <div className="task-comments__editor">
                    <Input.TextArea
                      value={editText}
                      maxLength={maxLength}
                      autoSize={{ minRows: 2, maxRows: 8 }}
                      aria-label={t('comments.edit')}
                      disabled={busy}
                      onChange={event => setEditText(event.target.value)}
                    />
                    <div className="task-comments__composer-actions">
                      <Button size="small" disabled={busy} onClick={() => setEditingId(null)}>{t('taskUi.cancel')}</Button>
                      <Button
                        type="primary"
                        size="small"
                        disabled={busy || !editText.trim()}
                        onClick={() => { void saveEdit(comment.id) }}
                      >
                        {t('taskUi.save')}
                      </Button>
                    </div>
                  </div>
                ) : (
                  <p className="task-comments__text">{comment.body}</p>
                )}

                {editingId !== comment.id && (comment.canEdit || comment.canDelete) && (
                  <div className="task-comments__actions">
                    {comment.canEdit && (
                      <button
                        type="button"
                        className="task-comments__link"
                        disabled={busy}
                        onClick={() => {
                          setEditText(comment.body)
                          setEditingId(comment.id)
                        }}
                      >
                        {t('comments.edit')}
                      </button>
                    )}
                    {comment.canDelete && (
                      <Popconfirm
                        title={t('comments.confirmDelete')}
                        okText={t('taskUi.delete')}
                        okButtonProps={{ danger: true }}
                        cancelText={t('taskUi.cancel')}
                        disabled={busy}
                        onConfirm={() => { void remove(comment.id) }}
                      >
                        <button type="button" className="task-comments__link" disabled={busy}>
                          {t('taskUi.delete')}
                        </button>
                      </Popconfirm>
                    )}
                  </div>
                )}
              </div>
            </li>
          ))}
        </ol>
      )}
    </section>
  )
}
