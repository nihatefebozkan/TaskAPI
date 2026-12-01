import { useEffect, useState } from 'react'
import { Tooltip } from 'antd'
import { useTranslation } from 'react-i18next'
import type { TaskCommitList } from '../../types/source'
import { formatDate, formatRelative } from '../../utils/date'
import { getTaskCommits } from '../../utils/sources'
import { taskCode } from '../../utils/tasks'

type TaskCommitsProps = {
  taskId: number
  taskNumber: number
  reloadKey: number
}

/** Görev detayı → Commit'ler: mesajında görevin kodu geçen commit'ler. Proje GitHub'a bağlı değilse hiç görünmez. */
export default function TaskCommits({ taskId, taskNumber, reloadKey }: TaskCommitsProps) {
  const { t, i18n } = useTranslation()
  const language = i18n.resolvedLanguage ?? 'tr'
  const [result, setResult] = useState<{ taskId: number; list: TaskCommitList } | null>(null)

  useEffect(() => {
    const controller = new AbortController()

    // Ek bilgi: alınamazsa bölüm gösterilmez, detay penceresi bozulmaz.
    getTaskCommits(taskId, controller.signal)
      .then(list => setResult({ taskId, list }))
      .catch(() => {})

    return () => controller.abort()
  }, [taskId, reloadKey])

  const list = result?.taskId === taskId ? result.list : null
  if (!list?.isConnected) return null

  return (
    <section className="task-detail__section task-commits">
      <h3 className="task-detail__heading">{t('taskCommits.title', { count: list.items.length })}</h3>

      {list.items.length === 0 ? (
        <p className="task-detail__muted">{t('taskCommits.empty', { code: taskCode(taskNumber) })}</p>
      ) : (
        <ul className="task-commits__list">
          {list.items.map(commit => (
            <li key={commit.sha} className="task-commits__item">
              <div className="task-commits__main">
                <span className="task-commits__message" title={commit.message}>{commit.message || '—'}</span>
                <span className="task-commits__meta">
                  <strong>{commit.username ?? commit.authorLogin ?? commit.authorName}</strong>
                  {' · '}
                  <Tooltip title={formatDate(commit.committedAt, language)}>
                    <time dateTime={commit.committedAt}>{formatRelative(commit.committedAt, language)}</time>
                  </Tooltip>
                  {' · '}
                  <span className="task-commits__add">+{commit.additions}</span>
                  {' '}
                  <span className="task-commits__del">−{commit.deletions}</span>
                </span>
              </div>
              <a className="task-commits__sha" href={commit.url} target="_blank" rel="noreferrer" title={t('sources.openOnGitHub')}>
                <code>{commit.sha.slice(0, 7)}</code>
              </a>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
