<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import { getAdminAttempt } from '@/api/statistics'
import AttemptStatusLabel from '@/components/AttemptStatusLabel.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { AttemptResponse } from '@/types/attempts'
import { attemptKindLabel, attemptSourceLabel } from '@/utils/attempts'
import { historyQuery, parsePositiveInt } from '@/utils/routeQuery'

const route = useRoute()
const userId = computed(() => parsePositiveInt(route.params.userId))
const attemptId = computed(() => parsePositiveInt(route.params.attemptId))
const attempt = ref<AttemptResponse | null>(null)
const loading = ref(false)
const error = ref('')
let controller: AbortController | null = null
let requestId = 0
let destroyed = false

const answeredCount = computed(
  () =>
    attempt.value?.questions.filter((question) => question.selectedOptionPosition !== null)
      .length ?? 0,
)
const duration = computed(() => {
  if (!attempt.value?.finishedAt) return null
  const milliseconds = Date.parse(attempt.value.finishedAt) - Date.parse(attempt.value.startedAt)
  if (!Number.isFinite(milliseconds)) return null
  const seconds = Math.max(0, Math.round(milliseconds / 1000))
  return `${Math.floor(seconds / 60)} мин. ${seconds % 60} сек.`
})

async function load(): Promise<void> {
  controller?.abort()
  const operation = ++requestId
  const session = getSessionGeneration()
  const currentUserId = userId.value
  const currentAttemptId = attemptId.value
  attempt.value = null
  error.value = ''
  loading.value = false
  if (!currentUserId || !currentAttemptId) {
    error.value = 'Некорректный идентификатор сотрудника или попытки.'
    return
  }
  const request = new AbortController()
  controller = request
  loading.value = true
  try {
    const response = await getAdminAttempt(currentUserId, currentAttemptId, request.signal)
    if (
      destroyed ||
      operation !== requestId ||
      session !== getSessionGeneration() ||
      userId.value !== currentUserId ||
      attemptId.value !== currentAttemptId
    )
      return
    attempt.value = response
  } catch (cause) {
    if (
      cause instanceof ApiAbortError ||
      destroyed ||
      operation !== requestId ||
      session !== getSessionGeneration()
    )
      return
    error.value =
      cause instanceof ApiError && cause.status === 404
        ? 'Попытка сотрудника не найдена.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось загрузить попытку.'
  } finally {
    if (!destroyed && operation === requestId && session === getSessionGeneration())
      loading.value = false
  }
}

function formatDate(value: string | null): string {
  return value ? new Date(value).toLocaleString('ru-RU') : '—'
}

watch(
  () => `${String(route.params.userId)}:${String(route.params.attemptId)}`,
  () => void load(),
  { immediate: true },
)
onBeforeUnmount(() => {
  destroyed = true
  requestId += 1
  controller?.abort()
})
</script>

<template>
  <section class="space-y-5">
    <div>
      <RouterLink
        class="text-sm font-semibold text-secondary hover:underline"
        :to="{
          name: 'admin-user-attempts',
          params: { id: route.params.userId },
          query: historyQuery(route.query),
        }"
        >← К истории сотрудника</RouterLink
      >
      <h1 class="mt-2 text-3xl font-bold">Подробности попытки</h1>
    </div>
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error" :message="error" :retry="load" />
    <template v-else-if="attempt">
      <div
        class="flex flex-wrap items-start justify-between gap-3 rounded-app border border-line bg-surface p-5"
      >
        <div>
          <p class="font-semibold text-brand">{{ attemptKindLabel(attempt.kind) }}</p>
          <p class="mt-1 text-muted">{{ attemptSourceLabel(attempt.source) }}</p>
        </div>
        <AttemptStatusLabel :attempt="attempt" />
      </div>
      <dl class="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <div class="rounded-app border border-line bg-surface p-4">
          <dt class="text-sm text-muted">Итог</dt>
          <dd class="text-xl font-bold">
            {{
              attempt.isPassed === true
                ? 'Сдан'
                : attempt.isPassed === false
                  ? 'Не сдан'
                  : 'Не определён'
            }}
          </dd>
        </div>
        <div class="rounded-app border border-line bg-surface p-4">
          <dt class="text-sm text-muted">Вопросов / отвечено</dt>
          <dd class="text-xl font-bold">{{ attempt.questionCount }} / {{ answeredCount }}</dd>
        </div>
        <div class="rounded-app border border-line bg-surface p-4">
          <dt class="text-sm text-muted">Правильных / ошибок</dt>
          <dd class="text-xl font-bold">
            {{ attempt.correctAnswers }} / {{ attempt.wrongAnswers }}
          </dd>
        </div>
        <div class="rounded-app border border-line bg-surface p-4">
          <dt class="text-sm text-muted">Без ответа</dt>
          <dd class="text-xl font-bold">{{ attempt.questionCount - answeredCount }}</dd>
        </div>
      </dl>
      <div class="rounded-app border border-line bg-surface p-4 text-sm text-muted">
        <p>Начало: {{ formatDate(attempt.startedAt) }}</p>
        <p class="mt-1">Завершение: {{ formatDate(attempt.finishedAt) }}</p>
        <p v-if="duration" class="mt-1">Продолжительность: {{ duration }}</p>
      </div>
      <section class="space-y-3">
        <h2 class="text-xl font-bold">Исторические вопросы</h2>
        <details
          v-for="(question, index) in attempt.questions"
          :key="question.id"
          class="rounded-app border border-line bg-surface"
        >
          <summary class="cursor-pointer p-4 font-semibold">
            {{ index + 1 }}. {{ question.questionText }}
          </summary>
          <div class="space-y-3 border-t border-line p-4">
            <p v-if="question.selectedOptionPosition === null" class="font-semibold text-muted">
              Без ответа
            </p>
            <ol class="space-y-2">
              <li
                v-for="option in question.options"
                :key="option.position"
                class="rounded-app border p-3 text-sm"
                :class="
                  option.position === question.selectedOptionPosition
                    ? question.isCorrect === true
                      ? 'border-success bg-success-soft'
                      : question.isCorrect === false
                        ? 'border-danger bg-danger-soft'
                        : 'border-line bg-canvas'
                    : option.isCorrect === true && question.selectedOptionPosition !== null
                      ? 'border-success bg-success-soft'
                      : 'border-line bg-canvas'
                "
              >
                <span class="font-semibold">{{ option.position }}.</span> {{ option.text
                }}<span
                  v-if="option.position === question.selectedOptionPosition"
                  class="ml-2 text-xs font-semibold"
                  >Выбран</span
                ><span
                  v-if="question.selectedOptionPosition !== null && option.isCorrect === true"
                  class="ml-2 text-xs font-semibold text-success"
                  >Правильный вариант</span
                >
              </li>
            </ol>
            <p
              v-if="question.selectedOptionPosition !== null && question.isCorrect !== undefined"
              class="text-sm font-semibold"
              :class="question.isCorrect ? 'text-success' : 'text-danger'"
            >
              {{ question.isCorrect ? 'Ответ правильный.' : 'Ответ неправильный.' }}
            </p>
          </div>
        </details>
      </section>
    </template>
  </section>
</template>
