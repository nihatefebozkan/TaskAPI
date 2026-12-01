import { theme as antdTheme } from 'antd'
import type { ThemeConfig } from 'antd'

export type ThemeMode = 'light' | 'dark'

/** Açık tema renkleri. Koyu tema aynı anahtarları taşır; arayüz yalnız CSS değişkenlerini kullanır. */
export const lightColors = {
    primary: '#4F46E5',
    primarySoft: '#EEF0FF',
    primaryText: '#3730A3',
    background: '#F7F8FA',
    surface: '#FFFFFF',
    elevated: '#FFFFFF',
    column: '#EEF0F4',
    border: '#E4E7EC',
    borderStrong: '#D0D5DD',
    surfaceMuted: '#F9FAFB',
    tooltip: '#1F2937',
    danger: '#B42318',
    dangerSoft: '#FEF3F2',
    text: '#111827',
    muted: '#5B6472',
    // Beyaz zeminde 4.5:1 üstü (AA); ipucu metni okunur kalır.
    placeholder: '#6B7280',
    textInverse: '#FFFFFF',
    success: '#16A34A',
    warning: '#B54708',
    candidateBg: '#F5F3FF',
    candidateText: '#4338CA',
}

/** Koyu tema: koyu gri zemin, bir ton açık kartlar; metin ve vurgu renkleri koyu zeminde AA kontrastını sağlar. */
export const darkColors: typeof lightColors = {
    primary: '#6366F1',
    primarySoft: '#262A4D',
    primaryText: '#A5B4FC',
    background: '#0F1115',
    surface: '#171A21',
    elevated: '#1E222B',
    column: '#1B1F27',
    border: '#2A2F3A',
    borderStrong: '#3A4150',
    surfaceMuted: '#1D2129',
    tooltip: '#2E3440',
    danger: '#F87171',
    dangerSoft: '#3B1C1C',
    text: '#E6E8EC',
    muted: '#9AA3B2',
    placeholder: '#7D8696',
    textInverse: '#FFFFFF',
    success: '#4ADE80',
    warning: '#FBBF24',
    candidateBg: '#272447',
    candidateText: '#C4B5FD',
}

const lightPriorityColors = [
    { bg: '#E0F2FE', text: '#075985' },
    { bg: '#FEF3C7', text: '#92400E' },
    { bg: '#FEE2E2', text: '#991B1B' },
] as const

const darkPriorityColors = [
    { bg: '#0C2A3F', text: '#7DD3FC' },
    { bg: '#3A2A0A', text: '#FCD34D' },
    { bg: '#3F1616', text: '#FCA5A5' },
] as const

// Gölge ve köşe ölçüleri: kart, panel, pencere ve açılır kutular aynı ölçeği kullanır.
export const shadows = {
    sm: '0 1px 2px rgb(16 24 40 / 6%)',
    md: '0 4px 12px -2px rgb(16 24 40 / 10%), 0 2px 4px -2px rgb(16 24 40 / 6%)',
    lg: '0 16px 32px -8px rgb(16 24 40 / 18%), 0 4px 8px -4px rgb(16 24 40 / 8%)',
} as const

// Koyu zeminde gölge daha koyu ve belirgin olmalı, yoksa kartlar zeminden ayrılmaz.
const darkShadows: Record<keyof typeof shadows, string> = {
    sm: '0 1px 2px rgb(0 0 0 / 40%)',
    md: '0 4px 12px -2px rgb(0 0 0 / 50%), 0 2px 4px -2px rgb(0 0 0 / 40%)',
    lg: '0 16px 32px -8px rgb(0 0 0 / 60%), 0 4px 8px -4px rgb(0 0 0 / 40%)',
}

export const radii = {
    sm: 8,
    md: 12,
    lg: 14,
} as const

// Boşluk ölçeği: CSS'te --app-space-1..6 olarak kullanılır.
export const spacing = {
    1: 4,
    2: 8,
    3: 12,
    4: 16,
    5: 24,
    6: 32,
} as const

export const fontFamily = '"Inter Variable", "Segoe UI", system-ui, sans-serif'

/** Seçilen temaya göre sayfa köküne yazılacak CSS değişkenleri. */
export function cssVariablesFor(mode: ThemeMode): Record<string, string> {
    const c = mode === 'dark' ? darkColors : lightColors
    const sh = mode === 'dark' ? darkShadows : shadows
    const pr = mode === 'dark' ? darkPriorityColors : lightPriorityColors

    return {
        '--app-primary': c.primary,
        '--app-primary-soft': c.primarySoft,
        '--app-primary-text': c.primaryText,
        '--app-bg': c.background,
        '--app-surface': c.surface,
        '--app-elevated': c.elevated,
        '--app-column': c.column,
        '--app-border': c.border,
        '--app-border-strong': c.borderStrong,
        '--app-surface-muted': c.surfaceMuted,
        '--app-danger': c.danger,
        '--app-danger-soft': c.dangerSoft,
        '--app-shadow-sm': sh.sm,
        '--app-shadow-md': sh.md,
        '--app-shadow-lg': sh.lg,
        '--app-radius-sm': radii.sm + 'px',
        '--app-radius': radii.md + 'px',
        '--app-radius-lg': radii.lg + 'px',
        '--app-text': c.text,
        '--app-muted': c.muted,
        '--app-placeholder': c.placeholder,
        '--app-text-inverse': c.textInverse,
        ...Object.fromEntries(
            Object.entries(spacing).map(([step, size]) => ['--app-space-' + step, size + 'px']),
        ),
        '--app-font': fontFamily,
        '--app-success': c.success,
        '--app-warning': c.warning,
        '--app-candidate-bg': c.candidateBg,
        '--app-candidate-text': c.candidateText,
        '--app-priority-low-bg': pr[0].bg,
        '--app-priority-low-text': pr[0].text,
        '--app-priority-medium-bg': pr[1].bg,
        '--app-priority-medium-text': pr[1].text,
        '--app-priority-high-bg': pr[2].bg,
        '--app-priority-high-text': pr[2].text,
    }
}

/** Ant Design teması; koyu modda AntD'nin koyu algoritması da açılır (tablo, açılır liste, tarih seçici…). */
export function antThemeFor(mode: ThemeMode): ThemeConfig {
    const c = mode === 'dark' ? darkColors : lightColors
    const sh = mode === 'dark' ? darkShadows : shadows

    return {
        algorithm: mode === 'dark' ? antdTheme.darkAlgorithm : antdTheme.defaultAlgorithm,
        token: {
            colorPrimary: c.primary,
            colorLink: mode === 'dark' ? c.primaryText : c.primary,
            colorText: c.text,
            colorTextSecondary: c.muted,
            colorTextPlaceholder: c.placeholder,
            colorBorder: c.border,
            colorBorderSecondary: c.border,
            colorBgLayout: c.background,
            colorBgContainer: c.surface,
            colorBgElevated: c.elevated,
            borderRadius: radii.sm,
            borderRadiusLG: radii.md,
            boxShadowSecondary: sh.lg,
            colorBgSpotlight: c.tooltip,
            colorError: c.danger,
            colorSuccess: c.success,
            colorWarning: c.warning,
            controlHeight: 36,
            fontFamily,
        },
        components: {
            Button: {
                fontWeight: 600,
                defaultShadow: 'none',
                primaryShadow: 'none',
            },
            Card: {
                headerFontSize: 18,
            },
            Table: {
                headerBg: c.surfaceMuted,
                headerColor: c.muted,
                headerSplitColor: 'transparent',
                rowHoverBg: c.surfaceMuted,
            },
            Modal: {
                titleFontSize: 17,
                borderRadiusLG: radii.lg,
                contentBg: c.surface,
                headerBg: c.surface,
            },
            Alert: {
                borderRadiusLG: radii.sm,
            },
            Popover: {
                titleMinWidth: 220,
                borderRadiusLG: radii.md,
            },
            Tooltip: {
                borderRadius: radii.sm,
            },
            Tag: {
                borderRadiusSM: 6,
                defaultBg: c.surfaceMuted,
            },
            Descriptions: {
                labelBg: c.surfaceMuted,
                labelColor: c.muted,
            },
            Tabs: {
                titleFontSize: 14,
                horizontalMargin: '0 0 20px 0',
            },
        },
    }
}

