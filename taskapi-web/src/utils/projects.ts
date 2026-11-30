import type { ProjectColumn, ProjectSummary, ProjectInput, ProjectItem, ProjectMember, UserProject } from '../types/project'
import { authenticatedRequest } from './auth'

export function getProjects(signal?: AbortSignal): Promise<ProjectItem[]> {
  return authenticatedRequest<ProjectItem[]>('api/Project/GetAll', { signal })
}

export function getProject(id: number): Promise<ProjectItem> {
  return authenticatedRequest<ProjectItem>(`api/Project/${id}`)
}

export function createProject(input: ProjectInput): Promise<ProjectItem> {
  return authenticatedRequest<ProjectItem>('api/Project/Create', {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export function updateProject(
  id: number,
  input: ProjectInput,
  adjustTasks = false,
): Promise<ProjectItem> {
  return authenticatedRequest<ProjectItem>(`api/Project/Update?id=${id}&adjustTasks=${adjustTasks}`, {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export function getProjectMembers(id: number, signal?: AbortSignal): Promise<ProjectMember[]> {
  return authenticatedRequest<ProjectMember[]>(`api/Project/Members?id=${id}`, { signal })
}

export function findProjectUser(id: number, userId: number): Promise<ProjectMember> {
  return authenticatedRequest<ProjectMember>(`api/Project/FindUser?id=${id}&userId=${userId}`)
}

/** Üye ekleme: adı aramayı içeren, projede olmayan kullanıcılar (en fazla 10). */
export function searchProjectUsers(id: number, search: string, signal?: AbortSignal): Promise<ProjectMember[]> {
  return authenticatedRequest<ProjectMember[]>(
    `api/Project/SearchUsers?id=${id}&search=${encodeURIComponent(search)}`, { signal })
}

export function addProjectMember(id: number, userId: number): Promise<ProjectMember[]> {
  return authenticatedRequest<ProjectMember[]>(
    `api/Project/AddMember?id=${id}&userId=${userId}`,
    { method: 'POST' },
  )
}

export function leaveProject(id: number): Promise<boolean> {
  return authenticatedRequest<boolean>(`api/Project/Leave?id=${id}`, { method: 'POST' })
}

export function removeProjectMember(id: number, userId: number): Promise<ProjectMember[]> {
  return authenticatedRequest<ProjectMember[]>(
    `api/Project/RemoveMember?id=${id}&userId=${userId}`,
    { method: 'DELETE' },
  )
}

/** Elle kapatma / yeniden açma (yalnız yönetici). */
export function closeProject(id: number): Promise<ProjectItem> {
  return authenticatedRequest<ProjectItem>(`api/Project/Close?id=${id}`, { method: 'POST' })
}

export function reopenProject(id: number): Promise<ProjectItem> {
  return authenticatedRequest<ProjectItem>(`api/Project/Reopen?id=${id}`, { method: 'POST' })
}

/** Kullanıcı detayı: kullanıcının projeleri ve yetkileri tek istekte. */
export function getUserProjects(userId: number, signal?: AbortSignal): Promise<UserProject[]> {
  return authenticatedRequest<UserProject[]>(`api/Project/UserProjects?userId=${userId}`, { signal })
}

export function transferProjectManager(id: number, userId: number): Promise<ProjectItem> {
  return authenticatedRequest<ProjectItem>(
    `api/Project/TransferManager?id=${id}&userId=${userId}`,
    { method: 'POST' },
  )
}

export function getProjectColumns(id: number, signal?: AbortSignal): Promise<ProjectColumn[]> {
  return authenticatedRequest<ProjectColumn[]>(`api/Project/Columns?id=${id}`, { signal })
}

export function addProjectColumn(projectId: number, name: string): Promise<ProjectColumn[]> {
  return authenticatedRequest<ProjectColumn[]>('api/Project/AddColumn', {
    method: 'POST',
    body: JSON.stringify({ projectId, name }),
  })
}

export function renameProjectColumn(columnId: number, name: string): Promise<ProjectColumn[]> {
  return authenticatedRequest<ProjectColumn[]>(
    `api/Project/RenameColumn?columnId=${columnId}&name=${encodeURIComponent(name)}`, { method: 'PUT' })
}

export function reorderProjectColumns(projectId: number, columnIds: number[]): Promise<ProjectColumn[]> {
  return authenticatedRequest<ProjectColumn[]>('api/Project/ReorderColumns', {
    method: 'PUT',
    body: JSON.stringify({ projectId, columnIds }),
  })
}

export function deleteProjectColumn(columnId: number): Promise<ProjectColumn[]> {
  return authenticatedRequest<ProjectColumn[]>(`api/Project/DeleteColumn?columnId=${columnId}`, { method: 'DELETE' })
}

export function getProjectSummary(id: number, signal?: AbortSignal): Promise<ProjectSummary> {
  return authenticatedRequest<ProjectSummary>(`api/Project/Summary?id=${id}`, { signal })
}
