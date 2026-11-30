import type { TFunction } from 'i18next'
import { AppModules } from '../types/role'
import type { AppModule } from '../types/role'

// Modül ve yetki seviyesi çeviri anahtarları; dizin AppModules / PermissionLevels değeridir.
// Roller ekranı ve profil aynı listeyi kullanır.
export const moduleKeys = [
  'roles.projects', 'roles.tasks', 'roles.users', 'roles.rolesModule',
] as const

export const levelKeys = [
  'roles.none', 'roles.viewLevel', 'roles.contributor',
] as const

// Her seviyenin neye izin verdiği (rol penceresinde ve tablonun altında gösterilir).
export const levelHintKeys = [
  'roles.levelHints.none', 'roles.levelHints.view', 'roles.levelHints.contributor',
] as const

export const moduleOrder: AppModule[] = [
  AppModules.Projects, AppModules.Tasks, AppModules.Users, AppModules.Roles,
]

// Sistem rolleri veritabanında Türkçe adla tutulur; arayüz diline göre çevrilerek gösterilir.
// Kullanıcının oluşturduğu rollerin adı olduğu gibi kalır.
const systemRoleKeys: Record<string, string> = {
  Admin: 'roles.systemNames.admin',
  'Kullanıcı': 'roles.systemNames.user',
}

export function roleLabel(name: string | null | undefined, t: TFunction) {
  if (!name) return '—'
  const key = systemRoleKeys[name]
  return key ? t(key) : name
}

// Yetki seviyesi rozet renkleri (Yok, Görüntüleme, Katkı).
export const levelTagColors = ['default', 'blue', 'green'] as const
