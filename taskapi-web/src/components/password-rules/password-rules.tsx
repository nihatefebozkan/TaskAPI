import { CheckCircleFilled, MinusCircleOutlined } from '@ant-design/icons'
import { useTranslation } from 'react-i18next'
import { passwordRules } from '../../utils/password'
import './styles/index.css'

/** Yeni şifre alanının altında kuralları gösterir; karşılanan kural yeşile döner. */
export default function PasswordRules({ value }: { value: string }) {
  const { t } = useTranslation()

  return (
    <ul className="password-rules" aria-label={t('passwordRules.title')}>
      {passwordRules.map(rule => {
        const met = rule.test(value)

        return (
          <li key={rule.key} className={'password-rules__item' + (met ? ' password-rules__item--met' : '')}>
            {met ? <CheckCircleFilled aria-hidden="true" /> : <MinusCircleOutlined aria-hidden="true" />}
            {t(rule.key)}
          </li>
        )
      })}
    </ul>
  )
}
