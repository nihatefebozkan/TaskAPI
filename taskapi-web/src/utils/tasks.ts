import { TaskStates } from '../types/task'
import type { AdminTaskFilters, AdminTaskItem, PagedResult, TaskFilters, TaskInput, TaskItem } from '../types/task'
import { authenticatedRequest } from './auth'

/** Görevin projedeki numarası: T-3. Commit mesajına bu yazılınca commit göreve bağlanır. */
export function taskCode(number: number) {
  return `T-${number}`
}

export function getTasks(
  projectId: number,
  filters: TaskFilters = {},
  signal?: AbortSignal,
): Promise<TaskItem[]> {
  const query = new URLSearchParams({ projectId: String(projectId) })

  for (const [key, value] of Object.entries(filters)) {
    if (value !== undefined && value !== null && value !== '') {
      query.set(key, String(value))
    }
  }

  return authenticatedRequest<TaskItem[]>(`api/Task/GetAll?${query.toString()}`, { signal })
}

export function getTask(id: number): Promise<TaskItem> {
  return authenticatedRequest<TaskItem>(`api/Task/${id}`)
}

export function createTask(
  projectId: number,
  input: Omit<TaskInput, 'state'>,
): Promise<TaskItem> {
  return authenticatedRequest<TaskItem>('api/Task/Create', {
    method: 'POST',
    body: JSON.stringify({
      ...input,
      projectId,
      state: TaskStates.Todo,
    }),
  })
}

export function updateTask(
  id: number,
  input: TaskInput,
): Promise<TaskItem> {
  return authenticatedRequest<TaskItem>(`api/Task/Update?id=${id}`, {
    method: 'POST',
    body: JSON.stringify(input),
  })
}

export function deleteTask(id: number): Promise<boolean> {
  return authenticatedRequest<boolean>(`api/Task/${id}`, {
    method: 'DELETE',
  })
}

export function getDeletedTasks(projectId: number, signal?: AbortSignal): Promise<TaskItem[]> {
  return authenticatedRequest<TaskItem[]>(`api/Task/Deleted?projectId=${projectId}`, { signal })
}

export function restoreTask(id: number): Promise<TaskItem> {
  return authenticatedRequest<TaskItem>(`api/Task/Restore?id=${id}`, { method: 'POST' })
}

export function takeTask(id: number): Promise<TaskItem> {
  return authenticatedRequest<TaskItem>(`api/Task/Take?id=${id}`, { method: 'POST' })
}

export function releaseTask(id: number): Promise<TaskItem> {
  return authenticatedRequest<TaskItem>(`api/Task/Release?id=${id}`, { method: 'POST' })
}
/** Admin Görevler ekranı: bütün projelerin görevleri, sunucu tarafında sayfalı. */
export function getAdminTasks(filters: AdminTaskFilters, signal?: AbortSignal): Promise<PagedResult<AdminTaskItem>> {
  const query = new URLSearchParams()

  for (const [key, value] of Object.entries(filters)) {
    if (value !== undefined && value !== null && value !== '' && value !== false) {
      query.set(key, String(value))
    }
  }

  return authenticatedRequest<PagedResult<AdminTaskItem>>(`api/Task/AdminList?${query.toString()}`, { signal })
}
