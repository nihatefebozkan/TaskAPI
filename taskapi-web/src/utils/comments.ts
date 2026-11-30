import type { TaskComment } from '../types/comment'
import { authenticatedRequest } from './auth'

export function getComments(taskId: number, signal?: AbortSignal): Promise<TaskComment[]> {
  return authenticatedRequest<TaskComment[]>(`api/Comment/GetAll?taskId=${taskId}`, { signal })
}

export function addComment(taskId: number, body: string): Promise<TaskComment> {
  return authenticatedRequest<TaskComment>('api/Comment/Create', {
    method: 'POST',
    body: JSON.stringify({ taskId, body }),
  })
}

export function updateComment(id: number, body: string): Promise<TaskComment> {
  return authenticatedRequest<TaskComment>(`api/Comment/Update?id=${id}`, {
    method: 'PUT',
    body: JSON.stringify({ body }),
  })
}

export function deleteComment(id: number): Promise<boolean> {
  return authenticatedRequest<boolean>(`api/Comment/Delete?id=${id}`, { method: 'DELETE' })
}
