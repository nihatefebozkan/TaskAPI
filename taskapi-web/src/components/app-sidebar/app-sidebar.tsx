import { useState } from 'react'
import type { ReactNode } from 'react'
import {
  CheckOutlined, DashboardOutlined, DownOutlined, MoonOutlined, RightOutlined, SunOutlined, FolderOpenOutlined, FolderOutlined, GlobalOutlined, LogoutOutlined, MenuFoldOutlined, MenuOutlined,
  MenuUnfoldOutlined, SafetyOutlined, TeamOutlined, UpOutlined, UserOutlined, UnorderedListOutlined } from '@ant-design/icons'
import { Button, Drawer, Dropdown, Grid, Tooltip } from 'antd'
import type { MenuProps } from 'antd'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate } from 'react-router'
import { useAuth } from '../../context/auth-context'
import { usePermissions } from '../../context/permissions-context'
import { useCurrentUsername } from '../../context/current-user'
import { AppModules, PermissionLevels } from '../../types/role'
import { languages } from '../../locales/i18n'
import { themePreferences, useThemeMode } from '../../context/theme-mode'
import { chooseTheme } from '../../context/theme-sync'
import { themeIcons, themeLabelKeys } from '../../common/theme-options'
import BrandLogo from '../brand-logo/brand-logo'
import NotificationBell from '../notification-bell/notification-bell'
import UserAvatar from '../user-avatar/user-avatar'
import './styles/index.css'

type NavItem = {
  to: string
  label: string
  icon: ReactNode
  visible: boolean
  /** Adres eşleşmesi; verilmezse yolun kendisi ve alt yolları. */
  active?: (pathname: string, search: URLSearchParams) => boolean
}

const collapsedKey = 'sidebarCollapsed'

function readCollapsed() {
  try {
    return localStorage.getItem(collapsedKey) === '1'
  } catch {
    return false
  }
}

function saveCollapsed(collapsed: boolean) {
  try {
    localStorage.setItem(collapsedKey, collapsed ? '1' : '0')
  } catch {
    // Depolama engellenmiş olabilir; tercih yalnız bu oturumda kalır.
  }
}

export default function AppSidebar() {
  const { t, i18n } = useTranslation()
  const { loggingOut, handleLogout } = useAuth()
  const { permissions, can } = usePermissions()
  const screens = Grid.useBreakpoint()
  const location = useLocation()
  const [collapsed, setCollapsed] = useState(readCollapsed)
  const [drawerOpen, setDrawerOpen] = useState(false)
  // Telefonda hesap menüsü elle açılıp kapanır; "Dil" satırı diller listesini menünün içinde açar.
  const [accountOpen, setAccountOpen] = useState(false)
  const [languageOpen, setLanguageOpen] = useState(false)
  const [themeOpen, setThemeOpen] = useState(false)
  const { preference: themePreference, mode: themeMode } = useThemeMode()
  const navigate = useNavigate()
  const username = useCurrentUsername()

  // useBreakpoint ilk çizimde boş gelebilir; o an masaüstü varsayılır, titreşim olmaz.
  const mobile = screens.lg === false
  const language = i18n.resolvedLanguage === 'en' ? 'en' : 'tr'

  // Telefonda bir sayfaya geçince çekmece kapanır.
  const [lastPath, setLastPath] = useState(location.pathname)
  if (lastPath !== location.pathname) {
    setLastPath(location.pathname)
    setDrawerOpen(false)
  }

  function toggle() {
    setCollapsed(current => {
      saveCollapsed(!current)
      return !current
    })
  }

  const roleLabel = permissions?.isMainAdmin
    ? t('users.mainAdmin')
    : permissions?.isAdmin ? t('users.admin') : t('account.member')

  // Admin tüm projeleri tek listede görür; diğerleri kendi açtıkları ve üyesi oldukları ayrı.
  const admin = permissions?.isAdmin === true
  const projectView = (pathname: string, search: URLSearchParams) =>
    pathname === '/projects' ? search.get('view') ?? 'mine' : null

  const navItems: NavItem[] = [
    { to: '/dashboard', label: t('dashboard.title'), icon: <DashboardOutlined />, visible: true },
    { to: '/projects', label: t('projects.title'), icon: <FolderOutlined />, visible: admin },
    {
      to: '/projects?view=mine',
      label: t('nav.myProjects'),
      icon: <FolderOutlined />,
      visible: !admin,
      active: (pathname, search) => projectView(pathname, search) === 'mine',
    },
    {
      to: '/projects?view=joined',
      label: t('nav.joinedProjects'),
      icon: <FolderOpenOutlined />,
      visible: !admin,
      active: (pathname, search) => projectView(pathname, search) === 'joined',
    },
    {
      to: '/tasks',
      label: t('adminTasks.menu'),
      icon: <UnorderedListOutlined />,
      visible: permissions?.isAdmin === true,
    },
    {
      to: '/users',
      label: t('users.title'),
      icon: <TeamOutlined />,
      visible: can(AppModules.Users, PermissionLevels.View),
    },
    {
      to: '/roles',
      label: t('roles.title'),
      icon: <SafetyOutlined />,
      visible: permissions?.isAdmin === true || can(AppModules.Roles, PermissionLevels.View),
    },
  ]

  const languageItems = languages.map(item => ({
    key: 'language:' + item.value,
    label: item.label,
    extra: item.value === language ? <CheckOutlined /> : undefined,
  }))

  const themeItems = themePreferences.map(value => ({
    key: 'theme:' + value,
    icon: themeIcons[value],
    label: t(themeLabelKeys[value]),
    extra: value === themePreference ? <CheckOutlined /> : undefined,
  }))
  const themeIcon = themeMode === 'dark' ? <MoonOutlined /> : <SunOutlined />

  const accountItems: MenuProps['items'] = [
    { key: 'profile', icon: <UserOutlined />, label: t('profile') },
    // Telefonda yana açılan alt menü ekran dışına düşer; "Dil" dokununca diller hemen altında açılır.
    ...(mobile
      ? [
          {
            key: 'language-toggle',
            icon: <GlobalOutlined />,
            label: t('language'),
            extra: languageOpen ? <DownOutlined /> : <RightOutlined />,
          },
          ...(languageOpen
            ? languageItems.map(item => ({ ...item, className: 'app-sidebar__language-option' }))
            : []),
        ]
      : [{ key: 'language', icon: <GlobalOutlined />, label: t('language'), children: languageItems }]),
    // Tema: dil ile aynı düzen (masaüstünde alt menü, telefonda altında açılan liste).
    ...(mobile
      ? [
          {
            key: 'theme-toggle',
            icon: themeIcon,
            label: t('theme'),
            extra: themeOpen ? <DownOutlined /> : <RightOutlined />,
          },
          ...(themeOpen
            ? themeItems.map(item => ({ ...item, className: 'app-sidebar__language-option' }))
            : []),
        ]
      : [{ key: 'theme', icon: themeIcon, label: t('theme'), children: themeItems }]),
    { type: 'divider' },
    { key: 'logout', icon: <LogoutOutlined />, label: t('logout'), danger: true, disabled: loggingOut },
  ]

  function onAccountClick({ key }: { key: string }) {
    if (key === 'language-toggle') {
      setLanguageOpen(open => !open)
      return
    }

    if (key === 'theme-toggle') {
      setThemeOpen(open => !open)
      return
    }

    setAccountOpen(false)
    setLanguageOpen(false)
    setThemeOpen(false)

    if (key === 'profile') {
      setDrawerOpen(false)
      void navigate('/profile')
    }
    if (key === 'logout') void handleLogout()
    if (key.startsWith('language:')) void i18n.changeLanguage(key.slice('language:'.length))
    if (key.startsWith('theme:')) chooseTheme(key.slice('theme:'.length) as typeof themePreference)
  }

  const compact = collapsed && !mobile

  function isItemActive(item: NavItem) {
    if (item.active) return item.active(location.pathname, new URLSearchParams(location.search))
    return location.pathname === item.to || location.pathname.startsWith(item.to + '/')
  }

  const nav = (
    <nav aria-label={t('menu')} className="app-sidebar__nav">
      {navItems.filter(item => item.visible).map(item => (
        <Tooltip key={item.to} title={compact ? item.label : undefined} placement="right">
          <Link
            to={item.to}
            aria-label={compact ? item.label : undefined}
            aria-current={isItemActive(item) ? 'page' : undefined}
            className={
              'app-sidebar__link' + (isItemActive(item) ? ' app-sidebar__link--active' : '')}
          >
            {item.icon}
            {!compact && item.label}
          </Link>
        </Tooltip>
      ))}
    </nav>
  )

  const account = (
    <Dropdown
      trigger={['click']}
      placement={mobile ? 'topLeft' : 'topRight'}
      open={accountOpen}
      onOpenChange={(open, info) => {
        // Menü içi tıklamalar kapanmayı onAccountClick'e bırakır ("Dil" açıkken menü açık kalır).
        if (info.source === 'menu') return
        setAccountOpen(open)
        if (!open) {
          setLanguageOpen(false)
          setThemeOpen(false)
        }
      }}
      menu={{ items: accountItems, onClick: onAccountClick }}
    >
      <button
        type="button"
        className={'app-sidebar__account' + (compact ? ' app-sidebar__account--compact' : '')}
        aria-label={t('account.menu')}
      >
        <UserAvatar name={username ?? '?'} size="lg" />
        {!compact && (
          <>
            <span className="app-sidebar__identity">
              <span className="app-sidebar__username">{username ?? '…'}</span>
              <span className="app-sidebar__role">{roleLabel}</span>
            </span>
            <UpOutlined className="app-sidebar__chevron" aria-hidden="true" />
          </>
        )}
      </button>
    </Dropdown>
  )

  return (
    <>
      {mobile ? (
        <header className="app-sidebar app-sidebar--mobile">
          {/* Telefonda T amblemi menü düğmesidir: içinde üç çizgi, yanında marka adı. */}
          <button
            type="button"
            className="app-sidebar__menu-button"
            aria-label={t('menu')}
            aria-expanded={drawerOpen}
            onClick={() => setDrawerOpen(true)}
          >
            <BrandLogo showName mark={<MenuOutlined />} />
          </button>
          <NotificationBell sheet />

          <Drawer
            open={drawerOpen}
            placement="left"
            size={280}
            closable={false}
            title={<BrandLogo showName />}
            rootClassName="app-sidebar__drawer"
            onClose={() => setDrawerOpen(false)}
          >
            {nav}
            <div className="app-sidebar__footer">{account}</div>
          </Drawer>
        </header>
      ) : (
        <aside className={'app-sidebar' + (compact ? ' app-sidebar--collapsed' : '')}>
          <div className="app-sidebar__top">
            <BrandLogo showName={!compact} />

            <Tooltip title={compact ? t('account.expand') : t('account.collapse')} placement="right">
              <Button
                type="text"
                aria-label={compact ? t('account.expand') : t('account.collapse')}
                aria-expanded={!compact}
                icon={compact ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
                onClick={toggle}
              />
            </Tooltip>
          </div>

          {nav}

          <div className="app-sidebar__footer">{account}</div>
        </aside>
      )}

    </>
  )
}
