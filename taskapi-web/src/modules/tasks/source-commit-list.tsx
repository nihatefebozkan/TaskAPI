import { Tooltip } from 'antd'
import { useTranslation } from 'react-i18next'
import type { SourceCommit } from '../../types/source'
import { formatDate, formatRelative } from '../../utils/date'

type SourceCommitListProps = {
  commits: SourceCommit[]
  compact?: boolean
}

/** Commit listesi: mesaj, yazar, ne zaman ve değişen satırlar; sha GitHub'daki commit'e gider. */
export default function SourceCommitList({ commits, compact = false }: SourceCommitListProps) {
  const { t, i18n } = useTranslation()
  const language = i18n.resolvedLanguage ?? 'tr'

  return (
    <ul className={'source-commits' + (compact ? ' source-commits--compact' : '')}>
      {commits.map(commit => (
        <li key={commit.sha} className="source-commits__item">
          <div className="source-commits__main">
            <span className="source-commits__message" title={commit.message}>{commit.message || '—'}</span>
            <span className="source-commits__meta">
              <strong>{commit.authorLogin ?? commit.authorName}</strong>
              {' · '}
              <Tooltip title={formatDate(commit.committedAt, language)}>
                <time dateTime={commit.committedAt}>{formatRelative(commit.committedAt, language)}</time>
              </Tooltip>
              {!compact && commit.changedFiles > 0 && (
                <>
                  {' · '}
                  {t('sources.changedFiles', { count: commit.changedFiles })}
                  {' '}
                  <span className="source-commits__add">+{commit.additions}</span>
                  {' '}
                  <span className="source-commits__del">−{commit.deletions}</span>
                </>
              )}
            </span>
          </div>
          <a className="source-commits__sha" href={commit.url} target="_blank" rel="noreferrer" title={t('sources.openOnGitHub')}>
            <code>{commit.sha.slice(0, 7)}</code>
          </a>
        </li>
      ))}
    </ul>
  )
}
