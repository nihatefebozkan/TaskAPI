import type { UserFilters, UserItem } from '../types/user'
import { authenticatedRequest } from './auth'

export function getUsers(
  filters: UserFilters = {},
  signal?: AbortSignal,
): Promise<UserItem[]> {
  const query = new URLSearchParams()

  for (const [key, value] of Object.entries(filters)) {
    if (value !== undefined && value !== null && value !== '') {
      query.set(key, String(value))
    }
  }

  const search = query.toString()
  const path = search ? `api/User/GetAll?${search}` : 'api/User/GetAll'

  return authenticatedRequest<UserItem[]>(path, { signal })
}
