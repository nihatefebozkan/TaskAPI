import type { ThemeConfig } from 'antd'

export const colors = {
    primary: '#4F46E5',
    primarySoft: '#EEF0FF',
    primaryText: '#3730A3',
    background: '#F7F8FA',
    surface: '#FFFFFF',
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
} as const

export const priorityColors = [
    { bg: '#E0F2FE', text: '#075985' },
    { bg: '#FEF3C7', text: '#92400E' },
    { bg: '#FEE2E2', text: '#991B1B' },
] as const

// Gölge ve köşe ölçüleri: kart, panel, pencere ve açılır kutular aynı ölçeği kullanır.
export const shadows = {
    sm: '0 1px 2px rgb(16 24 40 / 6%)',
    md: '0 4px 12px -2px rgb(16 24 40 / 10%), 0 2px 4px -2px rgb(16 24 40 / 6%)',
    lg: '0 16px 32px -8px rgb(16 24 40 / 18%), 0 4px 8px -4px rgb(16 24 40 / 8%)',
} as const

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

export const cssVariables: Record<string, string> = {
    '--app-primary': colors.primary,
    '--app-primary-soft': colors.primarySoft,
    '--app-primary-text': colors.primaryText,
    '--app-bg': colors.background,
    '--app-surface': colors.surface,
    '--app-column': colors.column,
    '--app-border': colors.border,
    '--app-border-strong': colors.borderStrong,
    '--app-surface-muted': colors.surfaceMuted,
    '--app-danger': colors.danger,
    '--app-danger-soft': colors.dangerSoft,
    '--app-shadow-sm': shadows.sm,
    '--app-shadow-md': shadows.md,
    '--app-shadow-lg': shadows.lg,
    '--app-radius-sm': radii.sm + 'px',
    '--app-radius': radii.md + 'px',
    '--app-radius-lg': radii.lg + 'px',
    '--app-text': colors.text,
    '--app-muted': colors.muted,
    '--app-placeholder': colors.placeholder,
    '--app-text-inverse': colors.textInverse,
    ...Object.fromEntries(
        Object.entries(spacing).map(([step, size]) => ['--app-space-' + step, size + 'px']),
    ),
    '--app-font': fontFamily,
    '--app-success': colors.success,
    '--app-warning': colors.warning,
    '--app-candidate-bg': colors.candidateBg,
    '--app-candidate-text': colors.candidateText,
    '--app-priority-low-bg': priorityColors[0].bg,
    '--app-priority-low-text': priorityColors[0].text,
    '--app-priority-medium-bg': priorityColors[1].bg,
    '--app-priority-medium-text': priorityColors[1].text,
    '--app-priority-high-bg': priorityColors[2].bg,
    '--app-priority-high-text': priorityColors[2].text,
}

export const appTheme: ThemeConfig = {
    token: {
        colorPrimary: colors.primary,
        colorLink: colors.primary,
        colorText: colors.text,
        colorTextSecondary: colors.muted,
        colorTextPlaceholder: colors.placeholder,
        colorBorder: colors.border,
        colorBorderSecondary: colors.border,
        colorBgLayout: colors.background,
        borderRadius: radii.sm,
        borderRadiusLG: radii.md,
        boxShadowSecondary: shadows.lg,
        colorBgSpotlight: colors.tooltip,
        colorError: colors.danger,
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
            headerBg: colors.surfaceMuted,
            headerColor: colors.muted,
            headerSplitColor: 'transparent',
            rowHoverBg: colors.surfaceMuted,
        },
        Modal: {
            titleFontSize: 17,
            borderRadiusLG: radii.lg,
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
            defaultBg: colors.surfaceMuted,
        },
        Descriptions: {
            labelBg: colors.surfaceMuted,
            labelColor: colors.muted,
        },
        Tabs: {
            titleFontSize: 14,
            horizontalMargin: '0 0 20px 0',
        },
    },
}