import { useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { Diff, Hunk, parseDiff } from 'react-diff-view'
import 'react-diff-view/style/index.css'
import { FileAddOutlined, FileExclamationOutlined, FileOutlined, MinusSquareOutlined } from '@ant-design/icons'
import { Alert, Segmented, Tag } from 'antd'
import { useTranslation } from 'react-i18next'
import EmptyState from '../empty-state/empty-state'
import './styles/index.css'

type DiffFileSummary = {
  path: string
  oldPath: string | null
  status: string
  additions: number
  deletions: number
  isBinary: boolean
}

type DiffViewerProps = {
  patch: string
  files: DiffFileSummary[]
  truncated?: boolean
}

const statusIcons: Record<string, ReactNode> = {
  Added: <FileAddOutlined />,
  Deleted: <MinusSquareOutlined />,
  Modified: <FileOutlined />,
  Renamed: <FileExclamationOutlined />,
}

/** Git diff çıktısını dosya dosya gösterir: eklenen satırlar yeşil, silinenler kırmızı. */
export default function DiffViewer({ patch, files, truncated = false }: DiffViewerProps) {
  const { t } = useTranslation()
  const [viewType, setViewType] = useState<'unified' | 'split'>('unified')
  const parsed = useMemo(() => {
    try {
      return parseDiff(patch, { nearbySequences: 'zip' })
    } catch {
      return []
    }
  }, [patch])

  if (files.length === 0) return <EmptyState compact title={t('diff.noChanges')} />

  const totals = files.reduce((sum, file) => ({ add: sum.add + file.additions, del: sum.del + file.deletions }), { add: 0, del: 0 })

  return (
    <div className="diff-viewer">
      <div className="diff-viewer__toolbar">
        <span>
          {t('diff.summary', { count: files.length })}{' '}
          <span className="diff-viewer__add">+{totals.add}</span>{' '}
          <span className="diff-viewer__del">−{totals.del}</span>
        </span>
        <Segmented<'unified' | 'split'>
          size="small"
          value={viewType}
          onChange={setViewType}
          options={[
            { value: 'unified', label: t('diff.unified') },
            { value: 'split', label: t('diff.split') },
          ]}
        />
      </div>

      {truncated && <Alert type="warning" showIcon title={t('diff.truncated')} />}

      <ul className="diff-viewer__files">
        {files.map(file => (
          <li key={file.path}>
            <a href={'#diff-' + encodeURIComponent(file.path)}>
              {statusIcons[file.status] ?? <FileOutlined />} {file.path}
            </a>
            <span className="diff-viewer__counts">
              {file.isBinary ? <Tag>{t('diff.binary')}</Tag> : (
                <>
                  <span className="diff-viewer__add">+{file.additions}</span>{' '}
                  <span className="diff-viewer__del">−{file.deletions}</span>
                </>
              )}
            </span>
          </li>
        ))}
      </ul>

      {parsed.map(file => {
        const path = file.type === 'delete' ? file.oldPath : file.newPath
        const summary = files.find(item => item.path === path)
        return (
          <section key={file.oldRevision + file.newRevision + path} id={'diff-' + encodeURIComponent(path)} className="diff-viewer__file">
            <header className="diff-viewer__file-head">
              <span className="diff-viewer__path">
                {file.type === 'rename' ? `${file.oldPath} → ${file.newPath}` : path}
              </span>
              <Tag color={file.type === 'add' ? 'success' : file.type === 'delete' ? 'error' : 'processing'}>
                {t('diff.type.' + file.type)}
              </Tag>
            </header>
            {summary?.isBinary || file.hunks.length === 0 ? (
              <p className="diff-viewer__binary">{t(summary?.isBinary ? 'diff.binaryHint' : 'diff.noTextChanges')}</p>
            ) : (
              <Diff viewType={viewType} diffType={file.type} hunks={file.hunks}>
                {hunks => hunks.map(hunk => <Hunk key={hunk.content} hunk={hunk} />)}
              </Diff>
            )}
          </section>
        )
      })}
    </div>
  )
}
