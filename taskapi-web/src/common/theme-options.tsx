import type { ReactNode } from 'react'
import { DesktopOutlined, MoonOutlined, SunOutlined } from '@ant-design/icons'
import type { ThemePreference } from '../context/theme-mode'

/** Tema seçeneklerinin simgesi ve çeviri anahtarı; giriş ekranı seçicisi ve hesap menüsü aynı listeyi kullanır. */
export const themeIcons: Record<ThemePreference, ReactNode> = {
  system: <DesktopOutlined />,
  light: <SunOutlined />,
  dark: <MoonOutlined />,
}

export const themeLabelKeys: Record<ThemePreference, string> = {
  system: 'themeSystem',
  light: 'themeLight',
  dark: 'themeDark',
}
