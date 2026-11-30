import type { SubTask } from '../types/comment'
import { authenticatedRequest } from './auth'

export function getSubTasks(taskId: number, signal?: AbortSignal): Promise<SubTask[]> {
  return authenticatedRequest<SubTask[]>(`api/SubTask/GetAll?taskId=${taskId}`, { signal })
}

export function addSubTask(taskId: number, title: string): Promise<SubTask[]> {
  return authenticatedRequest<SubTask[]>('api/SubTask/Create', {
    method: 'POST',
    body: JSON.stringify({ taskId, title }),
  })
}

export function updateSubTask(id: number, title: string, isDone: boolean): Promise<SubTask[]> {
  return authenticatedRequest<SubTask[]>(`api/SubTask/Update?id=${id}`, {
    method: 'PUT',
    body: JSON.stringify({ title, isDone }),
  })
}

export function deleteSubTask(id: number): Promise<SubTask[]> {
  return authenticatedRequest<SubTask[]>(`api/SubTask/Delete?id=${id}`, { method: 'DELETE' })
}
