import { readonly, ref } from 'vue'

const pending = ref(false)

export const attemptStartPending = readonly(pending)

export async function runAttemptStart<T>(operation: () => Promise<T>): Promise<T> {
  if (pending.value) throw new Error('Создание другой попытки уже выполняется.')
  pending.value = true
  try {
    return await operation()
  } finally {
    pending.value = false
  }
}
