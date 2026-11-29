import { api } from './http'
import type { ActivityResponse, StatisticsResponse } from '@/types/statistics'
import type { AttemptHistoryItem, AttemptResponse } from '@/types/attempts'
import type { GroupStatisticsResponse, UserStatisticsResponse } from '@/types/admin'
import type { PagedResponse } from '@/types/api'

export function getMyStatistics(signal?: AbortSignal): Promise<StatisticsResponse> {
  return api.get<StatisticsResponse>('/api/statistics/me', { signal })
}

export function getMyActivity(days: number, signal?: AbortSignal): Promise<ActivityResponse[]> {
  const query = new URLSearchParams({ days: String(days) })
  return api.get<ActivityResponse[]>(`/api/statistics/me/activity?${query}`, { signal })
}

const query = (values: Record<string, unknown>) => {
  const q = new URLSearchParams()
  for (const [key, value] of Object.entries(values))
    if (value !== undefined && value !== null && value !== '') q.set(key, String(value))
  return q.toString() ? `?${q}` : ''
}
export function getAdminUserStatistics(
  options: { page?: number; pageSize?: number; groupId?: number; signal?: AbortSignal } = {},
): Promise<PagedResponse<UserStatisticsResponse>> {
  return api.get(
    `/api/statistics/users${query({ page: options.page, pageSize: options.pageSize, groupId: options.groupId })}`,
    { signal: options.signal },
  )
}
export function getAdminUserStatisticsById(
  id: number,
  signal?: AbortSignal,
): Promise<UserStatisticsResponse> {
  return api.get(`/api/statistics/users/${id}`, { signal })
}
export function getAdminUserActivity(
  id: number,
  days: number,
  signal?: AbortSignal,
): Promise<ActivityResponse[]> {
  return api.get(`/api/statistics/users/${id}/activity?days=${days}`, { signal })
}
export function getAdminUserAttempts(
  id: number,
  options: {
    page?: number
    pageSize?: number
    kind?: number
    source?: number
    status?: number
    signal?: AbortSignal
  } = {},
): Promise<PagedResponse<AttemptHistoryItem>> {
  const { signal, ...params } = options
  return api.get(`/api/statistics/users/${id}/attempts${query(params)}`, { signal })
}
export function getAdminAttempt(
  userId: number,
  attemptId: number,
  signal?: AbortSignal,
): Promise<AttemptResponse> {
  return api.get(`/api/statistics/users/${userId}/attempts/${attemptId}`, { signal })
}
export function getAdminGroupStatistics(signal?: AbortSignal): Promise<GroupStatisticsResponse[]> {
  return api.get('/api/statistics/groups', { signal })
}
export function getAdminGroupStatisticsById(
  id: number,
  signal?: AbortSignal,
): Promise<GroupStatisticsResponse> {
  return api.get(`/api/statistics/groups/${id}`, { signal })
}
