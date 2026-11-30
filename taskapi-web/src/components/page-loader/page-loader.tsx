import { Spin } from 'antd'
import { useTranslation } from 'react-i18next'
import './styles/index.css'

export default function PageLoader() {
  const { t } = useTranslation()

  return (
    <div role="status" aria-label={t('loading')} className="page-loader">
      <Spin size="large" />
    </div>
  )
}
