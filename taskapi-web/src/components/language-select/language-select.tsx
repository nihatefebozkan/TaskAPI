import { Select } from 'antd'
import { useTranslation } from 'react-i18next'
import { languages } from '../../locales/i18n'
import './styles/index.css'

export default function LanguageSelect({ block = false }: { block?: boolean }) {
  const { t, i18n } = useTranslation()
  const language = i18n.resolvedLanguage === 'en' ? 'en' : 'tr'

  return (
    <Select
      aria-label={t('language')}
      value={language}
      className={'language-select' + (block ? ' language-select--block' : '')}
      options={[...languages]}
      onChange={value => { void i18n.changeLanguage(value) }}
    />
  )
}
