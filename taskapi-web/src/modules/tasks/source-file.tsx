import { useEffect, useState } from 'react'
import { ExportOutlined } from '@ant-design/icons'
import { Button, Skeleton } from 'antd'
import { useTranslation } from 'react-i18next'
import { Dialog, EmptyState, NoticeStack } from '../../components'
import type { SourceFile } from '../../types/source'
import { formatBytes } from '../../utils/files'
import { getErrorKey } from '../../utils/errors'
import { getSourceFile } from '../../utils/sources'

type SourceFileViewProps = {
  projectId: number
  /** Açılacak dosyanın yolu; null iken pencere kapalıdır. */
  path: string | null
  onClose: () => void
}

/** Kaynak gezgininde dosyaya tıklanınca içeriği salt okunur gösterilir; büyük/ikili dosyalar GitHub'da açılır. */
export default function SourceFileView({ projectId, path, onClose }: SourceFileViewProps) {
  const { t, i18n } = useTranslation()
  const language = i18n.resolvedLanguage ?? 'tr'
  // Sonuç yoluyla birlikte tutulur; başka dosya açılınca eskisi gösterilmez.
  const [result, setResult] = useState<{ path: string; file?: SourceFile; errorKey?: string } | null>(null)
  const current = result && result.path === path ? result : null
  const file = current?.file ?? null
  const errorKey = current?.errorKey ?? null

  useEffect(() => {
    if (!path) return
    const controller = new AbortController()

    getSourceFile(projectId, path, controller.signal)
      .then(loaded => setResult({ path, file: loaded }))
      .catch(error => { if (!controller.signal.aborted) setResult({ path, errorKey: getErrorKey(error) }) })

    return () => controller.abort()
  }, [projectId, path])

  const lines = file?.content?.split('\n') ?? []

  return (
    <Dialog
      open={path !== null}
      title={<span className="source-file__title">{path?.split('/').pop()}</span>}
      description={path}
      width={960}
      footer={
        file && (
          <Button icon={<ExportOutlined />} href={file.url} target="_blank" rel="noreferrer">
            {t('sources.openOnGitHub')}
          </Button>
        )
      }
      onCancel={onClose}
    >
      <NoticeStack notices={[errorKey && { type: 'error', title: t(errorKey) }]} />
      {!file && !errorKey && <Skeleton active paragraph={{ rows: 10 }} />}
      {file && (file.isBinary || file.content === null) && (
        <EmptyState compact title={t('sources.binaryFile')} description={formatBytes(file.size, language)} />
      )}
      {file && file.content !== null && (
        <div className="source-file">
          <pre className="source-file__code">
            {lines.map((line, index) => (
              <div key={index} className="source-file__line">
                <span className="source-file__number" aria-hidden="true">{index + 1}</span>
                <span className="source-file__text">{line || ' '}</span>
              </div>
            ))}
          </pre>
        </div>
      )}
    </Dialog>
  )
}
