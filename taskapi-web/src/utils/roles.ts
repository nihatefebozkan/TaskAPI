import type { ProjectItem, ProjectMember, ProjectPermission } from '../types/project'
import type { MyPermissions, RoleInput, RoleItem } from '../types/role'
import type { UserItem } from '../types/user'
import { authenticatedRequest } from './auth'

export function getMyPermissions(signal?: AbortSignal): Promise<MyPermissions> {
  return authenticatedRequest<MyPermissions>('api/Role/MyPermissions', { signal })
}

export function getRoles(signal?: AbortSignal): Promise<RoleItem[]> {
  return authenticatedRequest<RoleItem[]>('api/Role/GetAll', { signal })
}

export function createRole(input: RoleInput): Promise<RoleItem> {
  return authenticatedRequest<RoleItem>('api/Role/Create', {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export function updateRole(id: number, input: RoleInput): Promise<RoleItem> {
  return authenticatedRequest<RoleItem>(`api/Role/Update?id=${id}`, {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export function deleteRole(id: number): Promise<boolean> {
  return authenticatedRequest<boolean>(`api/Role/${id}`, {
    method: 'DELETE',
  })
}

export function setUserRoles(userId: number, roleIds: number[]): Promise<UserItem> {
  return authenticatedRequest<UserItem>(`api/Role/SetUserRoles?userId=${userId}`, {
    method: 'POST',
    body: JSON.stringify(roleIds),
  })
}

export function setAdmin(userId: number, isAdmin: boolean): Promise<UserItem> {
  return authenticatedRequest<UserItem>(
    `api/Role/SetAdmin?userId=${userId}&isAdmin=${isAdmin}`,
    { method: 'POST' },
  )
}

export function getManagedProjects(signal?: AbortSignal): Promise<ProjectItem[]> {
  return authenticatedRequest<ProjectItem[]>('api/Role/ManagedProjects', { signal })
}

export function getProjectMemberPermissions(
  projectId: number,
  signal?: AbortSignal,
): Promise<ProjectMember[]> {
  return authenticatedRequest<ProjectMember[]>(`api/Role/ProjectMembers?projectId=${projectId}`, { signal })
}

export function setMemberPermissions(
  projectId: number,
  userId: number,
  permissions: ProjectPermission[],
): Promise<ProjectMember[]> {
  return authenticatedRequest<ProjectMember[]>(
    `api/Role/SetMemberPermissions?projectId=${projectId}&userId=${userId}`,
    { method: 'POST', body: JSON.stringify(permissions) },
  )
}
