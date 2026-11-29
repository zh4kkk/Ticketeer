import { api } from './http'
import type { ActivityResponse, StatisticsResponse } from '@/types/statistics'

export function getMyStatistics(signal?: AbortSignal): Promise<StatisticsResponse> {
  return api.get<StatisticsResponse>('/api/statistics/me', { signal })
}

export function getMyActivity(days: number, signal?: AbortSignal): Promise<ActivityResponse[]> {
  const query = new URLSearchParams({ days: String(days) })
  return api.get<ActivityResponse[]>(`/api/statistics/me/activity?${query}`, { signal })
}
