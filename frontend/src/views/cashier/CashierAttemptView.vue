<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { getAttempt, submitAttemptAnswer } from '@/api/attempts'
import { ApiAbortError, ApiError } from '@/api/http'
import AppButton from '@/components/AppButton.vue'
import AppAlert from '@/components/AppAlert.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { AttemptQuestionResponse, AttemptResponse } from '@/types/attempts'
import { AttemptKindValue, AttemptSourceValue, AttemptStatusValue } from '@/types/attempts'
import { historyQuery, parsePositiveInt } from '@/utils/routeQuery'
import { getSessionGeneration } from '@/api/session'

const route = useRoute()
const router = useRouter()
const attempt = ref<AttemptResponse | null>(null)
const currentIndex = ref(0)
const selectedOption = ref<number | null>(null)
type AttemptPhase = 'loading' | 'ready' | 'submitting' | 'synchronizing' | 'requiresSync' | 'error'
type SyncReason = 'answer' | 'timeout' | 'background'

const phase = ref<AttemptPhase>('loading')
const syncReason = ref<SyncReason | null>(null)
const error = ref('')
const submitError = ref('')
const syncMessage = ref('')
const monotonicNow = ref(performance.now())
const synchronizedRemainingMs = ref<number | null>(null)
let synchronizedAt = performance.now()
let readController: AbortController | null = null
let lifecycleId = 0
let readId = 0
let timer: ReturnType<typeof setInterval> | undefined
let timeoutRetryTimer: ReturnType<typeof setTimeout> | undefined
let timeoutRefreshes = 0
let activeRead: Promise<boolean> | null = null
let syncAfterPost = false
let pendingQuestionId: number | null = null
let destroyed = false

const attemptId = computed(() => parsePositiveInt(route.params.id))
const currentQuestion = computed<AttemptQuestionResponse | null>(
  () => attempt.value?.questions[currentIndex.value] ?? null,
)
const isExam = computed(() => attempt.value?.kind === AttemptKindValue.Exam)
const isFinished = computed(
  () =>
    attempt.value?.status !== undefined && attempt.value.status !== AttemptStatusValue.InProgress,
)
const answeredCount = computed(
  () => attempt.value?.questions.filter((question) => question.answeredAt).length ?? 0,
)
const remainingSeconds = computed(() =>
  synchronizedRemainingMs.value === null
    ? null
    : Math.max(
        0,
        Math.ceil((synchronizedRemainingMs.value - (monotonicNow.value - synchronizedAt)) / 1000),
      ),
)
const formattedRemaining = computed(() => {
  if (remainingSeconds.value === null) return ''
  const minutes = Math.floor(remainingSeconds.value / 60)
  return `${minutes}:${String(remainingSeconds.value % 60).padStart(2, '0')}`
})
const canAnswer = computed(
  () =>
    !!attempt.value &&
    !isFinished.value &&
    phase.value === 'ready' &&
    !!currentQuestion.value &&
    !currentQuestion.value.answeredAt &&
    remainingSeconds.value !== 0,
)
const loading = computed(() => phase.value === 'loading')
const submitting = computed(() => phase.value === 'submitting')
const synchronizing = computed(() => phase.value === 'synchronizing')
const needsManualCheck = computed(() => phase.value === 'requiresSync')

function statusLabel(): string {
  if (!attempt.value) return ''
  if (attempt.value.status === AttemptStatusValue.Completed) return 'Попытка завершена'
  if (attempt.value.status === AttemptStatusValue.Failed) return 'Экзамен не сдан'
  if (attempt.value.status === AttemptStatusValue.TimedOut) return 'Время экзамена истекло'
  return ''
}

function syncSelection(): void {
  selectedOption.value = currentQuestion.value?.selectedOptionPosition ?? null
}

function isCurrent(life: number, value: number, session: number): boolean {
  return (
    !destroyed &&
    life === lifecycleId &&
    value === attemptId.value &&
    session === getSessionGeneration()
  )
}

function applyAttempt(
  response: AttemptResponse,
  preferredQuestionId?: number,
  roundTripMilliseconds = 0,
): void {
  if (response.status !== AttemptStatusValue.InProgress) {
    clearTimeoutRetry()
    syncAfterPost = false
    syncReason.value = null
  }
  const previousQuestionId = preferredQuestionId ?? currentQuestion.value?.id
  attempt.value = response
  const preferredIndex = previousQuestionId
    ? response.questions.findIndex((question) => question.id === previousQuestionId)
    : -1
  if (preferredIndex >= 0) currentIndex.value = preferredIndex
  else if (response.status === AttemptStatusValue.InProgress) selectFirstUnanswered(response)
  else currentIndex.value = Math.min(currentIndex.value, Math.max(0, response.questions.length - 1))
  const selected = response.questions[currentIndex.value]
  if (selected?.answeredAt || selectedOption.value === null || !selected) syncSelection()
  synchronizedAt = performance.now()
  monotonicNow.value = synchronizedAt
  if (response.timeLimitSeconds === null) {
    synchronizedRemainingMs.value = null
  } else {
    const deadline = Date.parse(response.startedAt) + response.timeLimitSeconds * 1000
    const serverTime = Date.parse(response.serverTime)
    synchronizedRemainingMs.value =
      Number.isFinite(deadline) && Number.isFinite(serverTime)
        ? Math.max(0, deadline - serverTime - Math.max(0, roundTripMilliseconds) / 2)
        : 0
  }
  updateTimer()
}

function selectFirstUnanswered(response: AttemptResponse): void {
  const index = response.questions.findIndex((question) => !question.answeredAt)
  currentIndex.value = index >= 0 ? index : 0
  syncSelection()
}

async function readAttempt(background = false, reason: SyncReason | null = null): Promise<boolean> {
  if (activeRead) return activeRead
  const value = attemptId.value
  const life = lifecycleId
  const operationId = ++readId
  const operationSession = getSessionGeneration()
  if (!background) {
    attempt.value = null
    error.value = ''
    syncMessage.value = ''
    phase.value = 'loading'
  }
  if (!value) {
    phase.value = 'error'
    error.value = 'Некорректный идентификатор попытки.'
    return false
  }
  const currentController = new AbortController()
  readController = currentController
  activeRead = (async () => {
    try {
      const requestStartedAt = performance.now()
      const response = await getAttempt(value, currentController.signal)
      const roundTripMilliseconds = performance.now() - requestStartedAt
      if (!isCurrent(life, value, operationSession) || operationId !== readId) return false
      applyAttempt(response, undefined, roundTripMilliseconds)
      if (!background) error.value = ''
      if (
        response.status !== AttemptStatusValue.InProgress ||
        remainingSeconds.value === null ||
        remainingSeconds.value > 0
      ) {
        timeoutRefreshes = 0
      }
      phase.value = 'ready'
      if (reason !== 'answer') syncMessage.value = ''
      return true
    } catch (e) {
      if (
        e instanceof ApiAbortError ||
        !isCurrent(life, value, operationSession) ||
        operationId !== readId
      )
        return false
      if (background) {
        phase.value = 'requiresSync'
      } else {
        error.value =
          e instanceof ApiError && e.status === 404
            ? 'Попытка не найдена.'
            : e instanceof ApiError
              ? e.message
              : 'Не удалось загрузить попытку.'
        phase.value = 'error'
      }
      return false
    } finally {
      if (operationId === readId && readController === currentController) {
        readController = null
      }
    }
  })().finally(() => {
    if (operationId === readId) activeRead = null
  })
  return activeRead
}

function load(): Promise<boolean> {
  return readAttempt()
}

function goTo(index: number): void {
  if (
    phase.value !== 'ready' ||
    !attempt.value ||
    index < 0 ||
    index >= attempt.value.questions.length
  )
    return
  currentIndex.value = index
  syncSelection()
}

async function synchronize(reason: SyncReason): Promise<boolean> {
  if (destroyed || !attemptId.value) return false
  if (phase.value === 'submitting') {
    syncAfterPost = true
    syncReason.value = reason
    return false
  }
  if (activeRead) return activeRead
  syncReason.value = reason
  syncMessage.value =
    reason === 'timeout'
      ? 'Время истекло. Проверяем состояние попытки на сервере…'
      : 'Проверяем состояние попытки на сервере…'
  phase.value = 'synchronizing'
  const life = lifecycleId
  const value = attemptId.value
  const session = getSessionGeneration()
  const success = await readAttempt(true, reason)
  if (!isCurrent(life, value, session)) return false
  if (!success) {
    phase.value = 'requiresSync'
    syncMessage.value =
      reason === 'timeout'
        ? 'Время истекло. Проверьте состояние попытки на сервере.'
        : reason === 'answer'
          ? 'Не удалось уточнить состояние ответа. Проверьте попытку вручную.'
          : 'Не удалось обновить состояние попытки. Повторите проверку вручную.'
    return false
  }
  const pending = pendingQuestionId
    ? attempt.value?.questions.find((question) => question.id === pendingQuestionId)
    : undefined
  if (
    reason === 'answer' &&
    pendingQuestionId !== null &&
    !pending?.answeredAt &&
    !isFinished.value
  ) {
    phase.value = 'ready'
    syncMessage.value = 'Ответ не сохранён. Можно отправить его ещё раз вручную.'
  } else {
    pendingQuestionId = pending?.answeredAt ? null : pendingQuestionId
    phase.value = 'ready'
    if (reason !== 'timeout') syncMessage.value = 'Состояние попытки обновлено.'
  }
  return true
}

async function manualSync(): Promise<void> {
  await synchronize(syncReason.value ?? 'background')
}

async function submit(): Promise<void> {
  const value = attemptId.value
  const life = lifecycleId
  const question = currentQuestion.value
  if (
    !value ||
    !question ||
    question.answeredAt ||
    selectedOption.value === null ||
    !canAnswer.value
  )
    return
  if (!question.options.some((option) => option.position === selectedOption.value)) return
  if (isExam.value && remainingSeconds.value === 0) {
    phase.value = 'requiresSync'
    syncReason.value = 'timeout'
    await synchronize('timeout')
    return
  }
  phase.value = 'submitting'
  submitError.value = ''
  syncMessage.value = ''
  const questionId = question.id
  const submittedPosition = selectedOption.value
  pendingQuestionId = questionId
  const operationSession = getSessionGeneration()
  try {
    const requestStartedAt = performance.now()
    const response = await submitAttemptAnswer(value, questionId, {
      selectedOptionPosition: submittedPosition,
    })
    const roundTripMilliseconds = performance.now() - requestStartedAt
    if (!isCurrent(life, value, operationSession)) return
    applyAttempt(response, questionId, roundTripMilliseconds)
    pendingQuestionId = null
    phase.value = 'ready'
    if (!syncAfterPost) syncReason.value = null
  } catch (e) {
    if (!isCurrent(life, value, operationSession)) return
    const uncertain =
      e instanceof ApiAbortError ||
      (e instanceof ApiError &&
        (e.kind === 'parse' || e.status === 0 || e.status === 409 || e.status >= 500))
    if (uncertain) {
      const syncReasonAfterPost: SyncReason = syncAfterPost ? 'timeout' : 'answer'
      syncAfterPost = false
      phase.value = 'synchronizing'
      syncReason.value = syncReasonAfterPost
      syncMessage.value = 'Проверяем состояние ответа на сервере…'
      await synchronize(syncReasonAfterPost)
    } else if (!(e instanceof ApiAbortError)) {
      submitError.value = e instanceof ApiError ? e.message : 'Не удалось отправить ответ.'
      phase.value = 'ready'
    }
  } finally {
    if (isCurrent(life, value, operationSession)) {
      if (syncAfterPost) {
        syncAfterPost = false
        const reason = syncReason.value ?? 'background'
        if (
          isCurrent(life, value, operationSession) &&
          attempt.value?.status === AttemptStatusValue.InProgress
        )
          void synchronize(reason)
      } else if (phase.value === 'submitting') {
        phase.value = 'ready'
      }
    }
  }
}

function updateTimer(): void {
  stopTimer()
  if (
    attempt.value?.kind !== AttemptKindValue.Exam ||
    attempt.value.status !== AttemptStatusValue.InProgress
  )
    return
  const life = lifecycleId
  const value = attemptId.value
  const session = getSessionGeneration()
  timer = setInterval(() => {
    if (!value || !isCurrent(life, value, session)) {
      stopTimer()
      return
    }
    monotonicNow.value = performance.now()
    if (remainingSeconds.value !== 0) return
    stopTimer()
    if (phase.value === 'submitting') {
      syncAfterPost = true
      syncReason.value = 'timeout'
      return
    }
    if (phase.value === 'synchronizing') return
    if (timeoutRefreshes < 3) {
      timeoutRefreshes += 1
      clearTimeout(timeoutRetryTimer)
      const retryLife = lifecycleId
      const retryValue = attemptId.value
      const retrySession = getSessionGeneration()
      timeoutRetryTimer = setTimeout(() => {
        if (retryValue && isCurrent(retryLife, retryValue, retrySession))
          void synchronize('timeout')
      }, 500)
    } else if (attempt.value?.status === AttemptStatusValue.InProgress) {
      phase.value = 'requiresSync'
      syncReason.value = 'timeout'
      syncMessage.value = 'Время истекло. Проверьте состояние попытки на сервере.'
    }
  }, 1000)
}

function stopTimer(): void {
  if (timer) clearInterval(timer)
  timer = undefined
}

function clearTimeoutRetry(): void {
  if (timeoutRetryTimer) clearTimeout(timeoutRetryTimer)
  timeoutRetryTimer = undefined
}

function handleVisibility(): void {
  monotonicNow.value = performance.now()
  if (
    document.visibilityState !== 'visible' ||
    attempt.value?.status !== AttemptStatusValue.InProgress ||
    phase.value === 'submitting' ||
    phase.value === 'synchronizing'
  )
    return
  if (remainingSeconds.value === 0) {
    if (timeoutRefreshes >= 3) {
      phase.value = 'requiresSync'
      syncReason.value = 'timeout'
      syncMessage.value = 'Время истекло. Проверьте состояние попытки на сервере.'
      return
    }
    timeoutRefreshes += 1
    void synchronize('timeout')
    return
  }
  void synchronize('background')
}

watch(
  attemptId,
  () => {
    lifecycleId += 1
    readId += 1
    readController?.abort()
    activeRead = null
    clearTimeoutRetry()
    attempt.value = null
    currentIndex.value = 0
    selectedOption.value = null
    pendingQuestionId = null
    syncAfterPost = false
    syncReason.value = null
    error.value = ''
    submitError.value = ''
    syncMessage.value = ''
    phase.value = 'loading'
    timeoutRefreshes = 0
    monotonicNow.value = performance.now()
    stopTimer()
    void load()
  },
  { immediate: true },
)
onMounted(() => {
  document.addEventListener('visibilitychange', handleVisibility)
  window.addEventListener('online', handleVisibility)
})
onBeforeUnmount(() => {
  destroyed = true
  lifecycleId += 1
  readId += 1
  readController?.abort()
  activeRead = null
  clearTimeoutRetry()
  stopTimer()
  document.removeEventListener('visibilitychange', handleVisibility)
  window.removeEventListener('online', handleVisibility)
})
</script>

<template>
  <section class="space-y-6">
    <div class="flex flex-wrap items-start justify-between gap-4">
      <div>
        <p class="text-sm font-semibold uppercase tracking-wider text-brand">
          {{ isExam ? 'Экзамен' : 'Тренировка' }}
        </p>
        <h1 class="mt-2 text-3xl font-bold text-ink">Прохождение</h1>
        <p v-if="attempt" class="mt-2 text-sm text-muted">
          {{
            attempt.source === AttemptSourceValue.Prepared
              ? 'Подготовленный вариант'
              : 'Случайная подборка'
          }}
        </p>
      </div>
      <div
        v-if="isExam && !isFinished && formattedRemaining"
        class="rounded-app bg-secondary-soft px-4 py-3 text-lg font-bold text-secondary"
        aria-live="polite"
      >
        Осталось {{ formattedRemaining }}
      </div>
    </div>
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error && !attempt" :message="error" :retry="load" />
    <template v-else-if="attempt">
      <AppAlert v-if="submitError" :message="submitError" />
      <div class="rounded-app border border-line bg-surface p-4 shadow-sm">
        <div class="flex flex-wrap justify-between gap-2 text-sm font-semibold text-ink">
          <span>Вопрос {{ currentIndex + 1 }} из {{ attempt.questionCount }}</span
          ><span>Отвечено: {{ answeredCount }}/{{ attempt.questionCount }}</span
          ><span
            >Правильных: {{ attempt.correctAnswers }} · Ошибок: {{ attempt.wrongAnswers }}</span
          >
        </div>
        <div class="mt-3 h-2 overflow-hidden rounded-full bg-canvas">
          <div
            class="h-full bg-brand transition-all"
            :style="{ width: `${(answeredCount / attempt.questionCount) * 100}%` }"
          />
        </div>
      </div>
      <div class="flex flex-wrap gap-2" aria-label="Навигация по вопросам">
        <button
          v-for="(question, index) in attempt.questions"
          :key="question.id"
          type="button"
          class="h-9 w-9 rounded-full border text-sm font-semibold focus-visible:outline-2 focus-visible:outline-brand"
          :class="
            index === currentIndex
              ? 'border-brand bg-brand text-white'
              : question.answeredAt
                ? 'border-success bg-success-soft text-success'
                : 'border-line bg-surface text-ink'
          "
          :disabled="submitting || synchronizing"
          @click="goTo(index)"
        >
          {{ index + 1 }}
        </button>
      </div>
      <article
        v-if="currentQuestion"
        class="rounded-app border border-line bg-surface p-5 shadow-sm sm:p-7"
      >
        <h2 class="text-xl font-semibold leading-8 text-ink">{{ currentQuestion.questionText }}</h2>
        <fieldset class="mt-6 space-y-3" :disabled="!canAnswer">
          <legend class="sr-only">Варианты ответа</legend>
          <label
            v-for="option in currentQuestion.options"
            :key="option.position"
            class="flex cursor-pointer gap-3 rounded-app border p-4 transition"
            :class="
              option.isCorrect === true
                ? 'border-success bg-success-soft'
                : option.isCorrect === false &&
                    option.position === currentQuestion.selectedOptionPosition
                  ? 'border-danger bg-danger-soft'
                  : option.position === currentQuestion.selectedOptionPosition
                    ? 'border-brand bg-brand-soft'
                    : 'border-line bg-canvas'
            "
          >
            <input
              v-model="selectedOption"
              class="mt-1"
              type="radio"
              :name="`attempt-question-${currentQuestion.id}`"
              :value="option.position"
              :disabled="!!currentQuestion.answeredAt"
            />
            <span class="min-w-0 text-ink"
              ><span class="font-semibold">{{ option.position }}.</span> {{ option.text
              }}<span
                v-if="
                  currentQuestion.answeredAt &&
                  option.position === currentQuestion.selectedOptionPosition
                "
                class="mt-1 block text-sm font-semibold"
                >Ваш ответ</span
              ><span
                v-if="currentQuestion.answeredAt && option.isCorrect === true"
                class="mt-1 block text-sm font-semibold text-success"
                >Правильный ответ</span
              ></span
            >
          </label>
        </fieldset>
        <p
          v-if="currentQuestion.answeredAt"
          class="mt-4 text-sm font-semibold"
          :class="currentQuestion.isCorrect ? 'text-success' : 'text-danger'"
        >
          {{ currentQuestion.isCorrect ? 'Ответ правильный.' : 'Ответ неправильный.' }}
        </p>
        <p
          v-if="syncMessage"
          class="mt-4 text-sm"
          :class="syncReason === 'background' ? 'text-muted' : 'text-warning'"
        >
          {{ syncMessage }}
        </p>
        <div class="mt-6 flex flex-wrap justify-between gap-3">
          <AppButton
            variant="secondary"
            :disabled="currentIndex === 0 || submitting || synchronizing"
            @click="goTo(currentIndex - 1)"
            >Назад</AppButton
          ><AppButton
            v-if="!currentQuestion.answeredAt"
            :disabled="!canAnswer || selectedOption === null"
            :loading="submitting"
            @click="submit"
            >Ответить</AppButton
          ><AppButton
            v-else
            :disabled="currentIndex >= attempt.questions.length - 1 || submitting || synchronizing"
            @click="goTo(currentIndex + 1)"
            >Следующий вопрос</AppButton
          >
        </div>
      </article>
      <div
        v-if="needsManualCheck"
        class="rounded-app border border-warning bg-warning-soft p-4 text-sm text-warning"
      >
        <p>
          {{
            syncReason === 'timeout'
              ? 'Время истекло, состояние попытки ещё не подтверждено сервером.'
              : syncReason === 'background'
                ? 'Фоновую проверку не удалось завершить.'
                : 'Состояние последнего ответа не удалось подтвердить автоматически.'
          }}
        </p>
        <AppButton class="mt-3" variant="secondary" :loading="synchronizing" @click="manualSync"
          >Проверить состояние попытки</AppButton
        >
      </div>
      <div
        v-if="isFinished"
        class="rounded-app border p-4"
        :class="
          attempt.status === AttemptStatusValue.Completed
            ? 'border-success bg-success-soft text-success'
            : 'border-danger bg-danger-soft text-danger'
        "
      >
        <p class="font-semibold">{{ statusLabel() }}</p>
        <AppButton
          class="mt-3"
          variant="secondary"
          @click="
            router.push({
              name: 'cashier-attempt-result',
              params: { id: attempt.id },
              query: historyQuery(route.query),
            })
          "
          >Посмотреть результат</AppButton
        >
      </div>
    </template>
  </section>
</template>
