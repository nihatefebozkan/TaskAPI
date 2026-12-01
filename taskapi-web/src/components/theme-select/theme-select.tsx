import { Select } from 'antd'
import { useTranslation } from 'react-i18next'
import { themePreferences, useThemeMode } from '../../context/theme-mode'
import type { ThemePreference } from '../../context/theme-mode'
import { chooseTheme } from '../../context/theme-sync'
import { themeIcons, themeLabelKeys } from '../../common/theme-options'
import './styles/index.css'

/** Açık / koyu / sistem teması seçici (giriş ekranının üst şeridinde). */
export default function ThemeSelect() {
  const { t } = useTranslation()
  const { preference } = useThemeMode()

  return (
    <Select<ThemePreference>
      aria-label={t('theme')}
      value={preference}
      className="theme-select"
      popupMatchSelectWidth={false}
      options={themePreferences.map(value => ({
        value,
        label: <span className="theme-select__option">{themeIcons[value]} {t(themeLabelKeys[value])}</span>,
      }))}
      onChange={chooseTheme}
    />
  )
}
