import type { ProjectLabel } from '../types/comment'
import { authenticatedRequest } from './auth'

/** Etiket rengi seçenekleri (#RRGGBB); sunucu her geçerli rengi kabul eder. */
export const labelColors = [
  '#1677FF', '#13C2C2', '#52C41A', '#FAAD14', '#FA8C16', '#F5222D', '#EB2F96', '#722ED1', '#8C8C8C',
]

export function getLabels(projectId: number, signal?: AbortSignal): Promise<ProjectLabel[]> {
  return authenticatedRequest<ProjectLabel[]>(`api/Label/GetAll?projectId=${projectId}`, { signal })
}

export function addLabel(projectId: number, name: string, color: string): Promise<ProjectLabel[]> {
  return authenticatedRequest<ProjectLabel[]>('api/Label/Create', {
    method: 'POST',
    body: JSON.stringify({ projectId, name, color }),
  })
}

export function updateLabel(id: number, name: string, color: string): Promise<ProjectLabel[]> {
  return authenticatedRequest<ProjectLabel[]>(`api/Label/Update?id=${id}`, {
    method: 'PUT',
    body: JSON.stringify({ name, color }),
  })
}

export function deleteLabel(id: number): Promise<ProjectLabel[]> {
  return authenticatedRequest<ProjectLabel[]>(`api/Label/Delete?id=${id}`, { method: 'DELETE' })
}

export function setTaskLabels(taskId: number, labelIds: number[]): Promise<number[]> {
  return authenticatedRequest<number[]>(`api/Label/SetTaskLabels?taskId=${taskId}`, {
    method: 'PUT',
    body: JSON.stringify(labelIds),
  })
}
