export interface ExamTimerSynchronization {
  remainingMilliseconds: number
  synchronizedAt: number
}

export function synchronizeExamTimer(
  startedAt: string,
  timeLimitSeconds: number,
  serverTime: string,
  monotonicNow: number,
): ExamTimerSynchronization | null {
  const deadline = Date.parse(startedAt) + timeLimitSeconds * 1000
  const synchronizedServerTime = Date.parse(serverTime)
  if (!Number.isFinite(deadline) || !Number.isFinite(synchronizedServerTime)) return null
  return {
    // serverTime is produced after request processing. Subtracting a share of the full RTT here
    // would count server processing twice and could make the UI expire before the backend.
    remainingMilliseconds: Math.max(0, deadline - synchronizedServerTime),
    synchronizedAt: monotonicNow,
  }
}

export function examRemainingSeconds(
  synchronization: ExamTimerSynchronization,
  monotonicNow: number,
): number {
  return Math.max(
    0,
    Math.ceil(
      (synchronization.remainingMilliseconds - (monotonicNow - synchronization.synchronizedAt)) /
        1000,
    ),
  )
}
