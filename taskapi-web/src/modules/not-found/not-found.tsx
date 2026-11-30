import { ArrowLeftOutlined, CompassOutlined, LockOutlined } from '@ant-design/icons'
import { Button } from 'antd'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { EmptyState, Page } from '../../components'
import './styles/index.css'

type NotFoundPageProps = {
  /** forbidden: sayfa var ama kullanıcının yetkisi yok. */
  kind?: 'notFound' | 'forbidden'
}

/** Var olmayan ya da yetki dışı bir adrese gidilince gösterilir; kullanıcıyı sessizce başka sayfaya atmaz. */
export default function NotFoundPage({ kind = 'notFound' }: NotFoundPageProps) {
  const { t } = useTranslation()
  const navigate = useNavigate()

  return (
    <Page title={t(`${kind}.title`)} className="not-found">
      <EmptyState
        bordered
        icon={kind === 'forbidden' ? <LockOutlined /> : <CompassOutlined />}
        title={t(`${kind}.hint`)}
        action={
          <Button type="primary" icon={<ArrowLeftOutlined />} onClick={() => navigate('/projects')}>
            {t('projects.backToProjects')}
          </Button>
        }
      />
    </Page>
  )
}
