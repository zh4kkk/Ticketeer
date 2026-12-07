import { describe, expect, it } from 'vitest'
import {
  getSessionGeneration,
  sessionDurationMilliseconds,
  setSessionGeneration,
} from '@/api/session'
import { historyQuery, parsePage, parseSearch } from '@/utils/routeQuery'

describe('session synchronization', () => {
  it('calculates expiry from server time without the client wall clock', () => {
    expect(sessionDurationMilliseconds('2026-01-01T10:30:00Z', '2026-01-01T10:00:00Z')).toBe(
      1_800_000,
    )
    expect(sessionDurationMilliseconds('invalid', '2026-01-01T10:00:00Z')).toBeNull()
  })

  it('changes generation so stale operations can be discarded', () => {
    setSessionGeneration(4)
    expect(getSessionGeneration()).toBe(4)
    setSessionGeneration(5)
    expect(getSessionGeneration()).toBe(5)
  })
})

describe('route query parsing', () => {
  it('normalizes page, search and history filters', () => {
    expect(parsePage('0')).toBe(1)
    expect(parsePage('3')).toBe(3)
    expect(parseSearch(`  ${'x'.repeat(250)}  `)).toHaveLength(200)
    expect(historyQuery({ page: '2', kind: '1', source: '0', status: '3' })).toEqual({
      page: '2',
      kind: '1',
      source: '0',
      status: '3',
    })
  })
})
