import { Typography } from 'antd'
import { useTranslation } from 'react-i18next'

type SourceCommandsProps = {
  cloneUrl: string
  branch: string
  /** Depoyu hiç almamış kullanıcıya önce klonlama komutu gösterilir. */
  showClone?: boolean
}

/** Deponun güncel halini almak için kopyalanabilir git komutları. */
export default function SourceCommands({ cloneUrl, branch, showClone = true }: SourceCommandsProps) {
  const { t } = useTranslation()

  return (
    <dl className="source-commands">
      {showClone && (
        <>
          <dt>{t('sources.cloneCommand')}</dt>
          <dd><Typography.Text code copyable>{`git clone -b ${branch} ${cloneUrl}`}</Typography.Text></dd>
        </>
      )}
      <dt>{t('sources.pullCommand')}</dt>
      <dd><Typography.Text code copyable>{`git pull origin ${branch}`}</Typography.Text></dd>
    </dl>
  )
}
