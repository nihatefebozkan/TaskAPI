import type { DashboardSummary } from '../types/dashboard'
import { authenticatedRequest } from './auth'

/**
 * Gösterge paneli özeti tek istekte; projectId verilirse yalnız o projenin sayıları.
 * managed: yönettiği projelerdeki bütün görevler (yalnız kendine atananlar yerine).
 */
export function getDashboardSummary(projectId?: number, signal?: AbortSignal, managed = false): Promise<DashboardSummary> {
  const params = new URLSearchParams()
  if (projectId) params.set('projectId', String(projectId))
  if (managed) params.set('managed', 'true')
  const search = params.toString()
  const query = search ? `?${search}` : ''
  return authenticatedRequest<DashboardSummary>(`api/Dashboard/Summary${query}`, { signal })
}
