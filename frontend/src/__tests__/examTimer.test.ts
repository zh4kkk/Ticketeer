import { describe, expect, it } from 'vitest'
import { examRemainingSeconds, synchronizeExamTimer } from '@/utils/examTimer'

describe('exam timer', () => {
  it('uses server timestamps and a monotonic elapsed duration', () => {
    const synchronization = synchronizeExamTimer(
      '2026-01-01T10:00:00Z',
      1200,
      '2026-01-01T10:19:00Z',
      5_000,
    )

    expect(synchronization).not.toBeNull()
    expect(synchronization?.remainingMilliseconds).toBe(60_000)
    expect(examRemainingSeconds(synchronization!, 34_001)).toBe(31)
    expect(examRemainingSeconds(synchronization!, 65_000)).toBe(0)
  })

  it('does not subtract request processing time or RTT from serverTime', () => {
    const synchronization = synchronizeExamTimer(
      '2026-01-01T10:00:00Z',
      1200,
      '2026-01-01T10:19:59.500Z',
      90_000,
    )

    expect(synchronization?.remainingMilliseconds).toBe(500)
    expect(examRemainingSeconds(synchronization!, 90_000)).toBe(1)
  })

  it('rejects invalid server timestamps instead of consulting the system clock', () => {
    expect(synchronizeExamTimer('invalid', 1200, 'invalid', 1)).toBeNull()
  })
})
