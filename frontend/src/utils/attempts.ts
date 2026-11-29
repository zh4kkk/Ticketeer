import { ApiError } from '@/api/http'
import type { AttemptHistoryItem, AttemptResponse } from '@/types/attempts'
import { AttemptKindValue, AttemptSourceValue, AttemptStatusValue } from '@/types/attempts'

type AttemptSummary = Pick<AttemptHistoryItem, 'kind' | 'status' | 'isPassed'>

export function attemptKindLabel(kind: AttemptSummary['kind']): string {
  return kind === AttemptKindValue.Training ? 'Тренировка' : 'Экзамен'
}

export function attemptSourceLabel(source: AttemptHistoryItem['source']): string {
  return source === AttemptSourceValue.Prepared ? 'Подготовленный вариант' : 'Случайный вариант'
}

export function attemptStatusLabel(attempt: AttemptSummary): string {
  if (attempt.status === AttemptStatusValue.InProgress) return 'В процессе'
  if (attempt.kind === AttemptKindValue.Training) return 'Тренировка завершена'
  if (attempt.status === AttemptStatusValue.TimedOut) return 'Время истекло'
  if (attempt.isPassed === true) return 'Экзамен сдан'
  if (attempt.isPassed === false) return 'Экзамен не сдан'
  return 'Экзамен завершён'
}

export function attemptStatusTone(
  attempt: AttemptSummary,
): 'neutral' | 'success' | 'danger' | 'warning' {
  if (attempt.status === AttemptStatusValue.InProgress) return 'warning'
  if (attempt.kind === AttemptKindValue.Training) return 'neutral'
  if (attempt.status === AttemptStatusValue.TimedOut || attempt.isPassed === false) return 'danger'
  return attempt.isPassed === true ? 'success' : 'neutral'
}

export function attemptTitle(attempt: AttemptHistoryItem): string {
  if (attempt.kind === AttemptKindValue.Training)
    return (
      attempt.ticketTitle ??
      (attempt.source === AttemptSourceValue.Prepared ? 'Учебный билет' : 'Случайная тренировка')
    )
  return (
    attempt.examTitle ??
    (attempt.source === AttemptSourceValue.Prepared ? 'Экзамен' : 'Случайный экзамен')
  )
}

export function isUncertainMutationError(error: unknown): boolean {
  return (
    error instanceof ApiError &&
    (error.kind === 'network' || error.kind === 'parse' || error.status >= 500)
  )
}

export function asHistorySummary(attempt: AttemptResponse): AttemptSummary {
  return attempt
}
