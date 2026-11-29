<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { getAttempt } from '@/api/attempts'
import { ApiAbortError, ApiError } from '@/api/http'
import AppButton from '@/components/AppButton.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { AttemptResponse } from '@/types/attempts'
import { AttemptKindValue, AttemptSourceValue, AttemptStatusValue } from '@/types/attempts'
import { historyQuery, parsePositiveInt } from '@/utils/routeQuery'
import { getSessionGeneration } from '@/api/session'

const route = useRoute()
const router = useRouter()
const attempt = ref<AttemptResponse | null>(null)
const loading = ref(false)
const error = ref('')
let controller: AbortController | null = null
let requestId = 0
let destroyed = false

const id = computed(() => parsePositiveInt(route.params.id))
const answeredCount = computed(
  () => attempt.value?.questions.filter((question) => question.answeredAt).length ?? 0,
)
const duration = computed(() => {
  if (!attempt.value?.finishedAt) return null
  const seconds = Math.max(
    0,
    Math.round((Date.parse(attempt.value.finishedAt) - Date.parse(attempt.value.startedAt)) / 1000),
  )
  return `${Math.floor(seconds / 60)} мин. ${seconds % 60} сек.`
})
const statusText = computed(() => {
  if (!attempt.value) return ''
  if (attempt.value.kind === AttemptKindValue.Training) return 'Тренировка завершена'
  if (attempt.value.status === AttemptStatusValue.TimedOut) return 'Время экзамена истекло'
  if (attempt.value.status === AttemptStatusValue.Completed && attempt.value.isPassed === true)
    return 'Экзамен сдан'
  if (attempt.value.status === AttemptStatusValue.Failed || attempt.value.isPassed === false)
    return 'Экзамен не сдан'
  if (attempt.value.status === AttemptStatusValue.Completed) return 'Экзамен завершён'
  return 'Попытка ещё продолжается'
})

async function load(): Promise<void> {
  controller?.abort()
  const currentRequest = ++requestId
  const operationSession = getSessionGeneration()
  attempt.value = null
  error.value = ''
  if (!id.value) {
    error.value = 'Некорректный идентификатор попытки.'
    loading.value = false
    return
  }
  controller = new AbortController()
  loading.value = true
  try {
    const response = await getAttempt(id.value, controller.signal)
    if (
      destroyed ||
      currentRequest !== requestId ||
      operationSession !== getSessionGeneration() ||
      id.value !== parsePositiveInt(route.params.id)
    )
      return
    if (response.status === AttemptStatusValue.InProgress) {
      await router.replace({
        name: 'cashier-attempt',
        params: { id: response.id },
        query: historyQuery(route.query),
      })
      return
    }
    attempt.value = response
  } catch (e) {
    if (
      e instanceof ApiAbortError ||
      destroyed ||
      currentRequest !== requestId ||
      operationSession !== getSessionGeneration()
    )
      return
    error.value =
      e instanceof ApiError && e.status === 404
        ? 'Попытка не найдена.'
        : e instanceof ApiError
          ? e.message
          : 'Не удалось загрузить результат.'
  } finally {
    if (currentRequest === requestId && operationSession === getSessionGeneration() && !destroyed)
      loading.value = false
  }
}

watch(id, () => void load(), { immediate: true })
onBeforeUnmount(() => {
  destroyed = true
  requestId += 1
  controller?.abort()
})
</script>

<template>
  <section class="mx-auto max-w-3xl space-y-6">
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error" :message="error" :retry="load" />
    <template v-else-if="attempt">
      <div>
        <p class="text-sm font-semibold uppercase tracking-wider text-brand">
          {{ attempt.kind === AttemptKindValue.Training ? 'Тренировка' : 'Экзамен' }}
        </p>
        <h1 class="mt-2 text-3xl font-bold text-ink">{{ statusText }}</h1>
        <p class="mt-2 text-muted">
          {{
            attempt.source === AttemptSourceValue.Prepared
              ? 'Подготовленный вариант'
              : 'Случайная подборка'
          }}
        </p>
      </div>
      <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div class="rounded-app border border-line bg-surface p-4">
          <p class="text-sm text-muted">Вопросов</p>
          <p class="mt-1 text-2xl font-bold text-ink">{{ attempt.questionCount }}</p>
        </div>
        <div class="rounded-app border border-line bg-surface p-4">
          <p class="text-sm text-muted">Отвечено</p>
          <p class="mt-1 text-2xl font-bold text-ink">{{ answeredCount }}</p>
        </div>
        <div class="rounded-app border border-line bg-surface p-4">
          <p class="text-sm text-muted">Правильных</p>
          <p class="mt-1 text-2xl font-bold text-success">{{ attempt.correctAnswers }}</p>
        </div>
        <div class="rounded-app border border-line bg-surface p-4">
          <p class="text-sm text-muted">Ошибок</p>
          <p class="mt-1 text-2xl font-bold text-danger">{{ attempt.wrongAnswers }}</p>
        </div>
      </div>
      <div class="rounded-app border border-line bg-surface p-5 text-sm text-muted shadow-sm">
        <p>Без ответа: {{ attempt.questionCount - answeredCount }}</p>
        <p class="mt-2">Начало: {{ new Date(attempt.startedAt).toLocaleString('ru-RU') }}</p>
        <p v-if="attempt.finishedAt" class="mt-2">
          Завершение: {{ new Date(attempt.finishedAt).toLocaleString('ru-RU') }}
        </p>
        <p v-if="duration" class="mt-2">Продолжительность: {{ duration }}</p>
      </div>
      <div class="flex flex-wrap gap-3">
        <AppButton variant="secondary" @click="router.push({ name: 'cashier-home' })"
          >На главную</AppButton
        ><AppButton
          variant="secondary"
          @click="
            router.push({
              name:
                attempt.kind === AttemptKindValue.Training ? 'cashier-tickets' : 'cashier-exams',
            })
          "
          >К каталогу</AppButton
        >
        <AppButton
          variant="secondary"
          @click="router.push({ name: 'cashier-history', query: historyQuery(route.query) })"
          >К истории</AppButton
        >
      </div>
      <section class="space-y-3">
        <h2 class="text-xl font-bold text-ink">Вопросы попытки</h2>
        <details
          v-for="(question, index) in attempt.questions"
          :key="question.id"
          class="rounded-app border border-line bg-surface shadow-sm"
        >
          <summary class="cursor-pointer px-4 py-4 font-semibold text-ink">
            Вопрос {{ index + 1 }}: {{ question.questionText }}
          </summary>
          <div class="space-y-3 border-t border-line p-4">
            <p
              v-if="question.selectedOptionPosition === null"
              class="text-sm font-semibold text-muted"
            >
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
                <span class="font-semibold">{{ option.position }}.</span> {{ option.text }}
                <span
                  v-if="option.position === question.selectedOptionPosition"
                  class="ml-2 text-xs font-semibold"
                  >Ваш ответ</span
                >
                <span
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
