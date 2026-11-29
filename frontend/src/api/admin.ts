import { api } from './http'
import type {
  CreateUserRequest,
  ExamRequest,
  ExamResponse,
  ExamListResponse,
  GroupRequest,
  GroupResponse,
  QuestionListResponse,
  QuestionRequest,
  QuestionResponse,
  ResetPasswordRequest,
  TicketRequest,
  TicketResponse,
  TicketListResponse,
  TopicRequest,
  TopicResponse,
  UpdateUserRequest,
  UserResponse,
} from '@/types/admin'
const qs = (values: Record<string, unknown>) => {
  const q = new URLSearchParams()
  for (const [k, v] of Object.entries(values))
    if (v !== undefined && v !== null && v !== '') q.set(k, String(v))
  return q.toString() ? `?${q}` : ''
}
export const usersApi = {
  list: (signal?: AbortSignal) => api.get<UserResponse[]>('/api/users', { signal }),
  get: (id: number, signal?: AbortSignal) => api.get<UserResponse>(`/api/users/${id}`, { signal }),
  create: (body: CreateUserRequest) => api.post<UserResponse>('/api/users', body),
  update: (id: number, body: UpdateUserRequest) => api.put<UserResponse>(`/api/users/${id}`, body),
  resetPassword: (id: number, body: ResetPasswordRequest) =>
    api.post(`/api/users/${id}/reset-password`, body, { responseType: 'empty' }),
}
export const groupsApi = {
  list: (signal?: AbortSignal) => api.get<GroupResponse[]>('/api/groups', { signal }),
  get: (id: number, signal?: AbortSignal) =>
    api.get<GroupResponse>(`/api/groups/${id}`, { signal }),
  create: (body: GroupRequest) => api.post<GroupResponse>('/api/groups', body),
  update: (id: number, body: GroupRequest) => api.put<GroupResponse>(`/api/groups/${id}`, body),
  remove: (id: number) => api.delete(`/api/groups/${id}`),
}
export const topicsApi = {
  list: (search: string, signal?: AbortSignal) =>
    api.get<TopicResponse[]>(`/api/topics${qs({ search })}`, { signal }),
  get: (id: number, signal?: AbortSignal) =>
    api.get<TopicResponse>(`/api/topics/${id}`, { signal }),
  create: (body: TopicRequest) => api.post<TopicResponse>('/api/topics', body),
  update: (id: number, body: TopicRequest) => api.put<TopicResponse>(`/api/topics/${id}`, body),
  remove: (id: number) => api.delete(`/api/topics/${id}`),
}
export const questionsApi = {
  list: (opts: { search?: string; topicId?: number; signal?: AbortSignal } = {}) =>
    api.get<QuestionListResponse[]>(
      `/api/questions${qs({ search: opts.search, topicId: opts.topicId })}`,
      { signal: opts.signal },
    ),
  get: (id: number, signal?: AbortSignal) =>
    api.get<QuestionResponse>(`/api/questions/${id}`, { signal }),
  create: (body: QuestionRequest) => api.post<QuestionResponse>('/api/questions', body),
  update: (id: number, body: QuestionRequest) =>
    api.put<QuestionResponse>(`/api/questions/${id}`, body),
  remove: (id: number) => api.delete(`/api/questions/${id}`),
}
export const ticketsApi = {
  list: (opts: { search?: string; topicId?: number; signal?: AbortSignal } = {}) =>
    api.get<TicketListResponse[]>(
      `/api/tickets${qs({ search: opts.search, topicId: opts.topicId })}`,
      { signal: opts.signal },
    ),
  get: (id: number, signal?: AbortSignal) =>
    api.get<TicketResponse>(`/api/tickets/${id}`, { signal }),
  create: (body: TicketRequest) => api.post<TicketResponse>('/api/tickets', body),
  update: (id: number, body: TicketRequest) => api.put<TicketResponse>(`/api/tickets/${id}`, body),
  remove: (id: number) => api.delete(`/api/tickets/${id}`),
}
export const examsApi = {
  list: (search: string = '', signal?: AbortSignal) =>
    api.get<ExamListResponse[]>(`/api/exams${qs({ search })}`, { signal }),
  get: (id: number, signal?: AbortSignal) => api.get<ExamResponse>(`/api/exams/${id}`, { signal }),
  create: (body: ExamRequest) => api.post<ExamResponse>('/api/exams', body),
  update: (id: number, body: ExamRequest) => api.put<ExamResponse>(`/api/exams/${id}`, body),
  remove: (id: number) => api.delete(`/api/exams/${id}`),
}
