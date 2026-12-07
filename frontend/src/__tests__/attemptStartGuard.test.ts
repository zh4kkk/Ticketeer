import { describe, expect, it } from 'vitest'
import { attemptStartPending, runAttemptStart } from '@/utils/attemptStartGuard'

describe('attemptStartGuard', () => {
  it('blocks every second start until the first request settles and then releases the lock', async () => {
    let resolveFirst!: (value: number) => void
    const first = runAttemptStart(
      () =>
        new Promise<number>((resolve) => {
          resolveFirst = resolve
        }),
    )

    expect(attemptStartPending.value).toBe(true)
    await expect(runAttemptStart(async () => 2)).rejects.toThrow(
      'Создание другой попытки уже выполняется.',
    )
    resolveFirst(1)
    await expect(first).resolves.toBe(1)
    expect(attemptStartPending.value).toBe(false)
    await expect(runAttemptStart(async () => 3)).resolves.toBe(3)
  })

  it('releases the lock after a failed request', async () => {
    await expect(
      runAttemptStart(async () => {
        throw new Error('network')
      }),
    ).rejects.toThrow('network')
    expect(attemptStartPending.value).toBe(false)
  })
})
