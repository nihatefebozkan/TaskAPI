import { ProjectPermissions } from '../types/project'

/** Proje içi ek yetkiler, çeviri anahtarları ve kısa açıklamaları; yetki ekranı ve kullanıcı detayı aynı listeyi kullanır. */
export const projectPermissionLabels = [
  { permission: ProjectPermissions.EditCompletedTask, label: 'roles.editCompletedTask', hint: 'roles.editCompletedTaskHint' },
  { permission: ProjectPermissions.ManageDeletedTasks, label: 'roles.manageDeletedTasks', hint: 'roles.manageDeletedTasksHint' },
  { permission: ProjectPermissions.SelectCandidates, label: 'roles.selectCandidates', hint: 'roles.selectCandidatesHint' },
  { permission: ProjectPermissions.ReleaseTask, label: 'roles.releaseTask', hint: 'roles.releaseTaskHint' },
] as const
