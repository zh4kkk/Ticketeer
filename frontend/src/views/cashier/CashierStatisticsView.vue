<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { getMyActivity, getMyStatistics } from '@/api/statistics'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import ActivityChart from '@/components/statistics/ActivityChart.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { ActivityResponse, StatisticsResponse } from '@/types/statistics'

const statistics = ref<StatisticsResponse | null>(null)
const activity = ref<ActivityResponse[]>([])
const statisticsLoading = ref(false)
const activityLoading = ref(false)
const statisticsError = ref('')
const activityError = ref('')
const period = ref<7 | 30 | 90>(30)
let statisticsController: AbortController | null = null
let activityController: AbortController | null = null
let statisticsRequest = 0
let activityRequest = 0
let destroyed = false

function percentage(value: number): string {
  return `${new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 2 }).format(value)}%`
}

function progressWidth(value: number): string {
  return `${Math.min(100, Math.max(0, value))}%`
}

async function loadStatistics(): Promise<void> {
  statisticsController?.abort()
  const controller = new AbortController()
  statisticsController = controller
  const operation = ++statisticsRequest
  const session = getSessionGeneration()
  statisticsLoading.value = true
  statisticsError.value = ''
  try {
    const response = await getMyStatistics(controller.signal)
    if (destroyed || operation !== statisticsRequest || session !== getSessionGeneration()) return
    statistics.value = response
  } catch (cause) {
    if (
      cause instanceof ApiAbortError ||
      destroyed ||
      operation !== statisticsRequest ||
      session !== getSessionGeneration()
    )
      return
    statistics.value = null
    statisticsError.value =
      cause instanceof ApiError ? cause.message : 'Не удалось загрузить статистику.'
  } finally {
    if (!destroyed && operation === statisticsRequest && session === getSessionGeneration())
      statisticsLoading.value = false
  }
}

async function loadActivity(): Promise<void> {
  activityController?.abort()
  const controller = new AbortController()
  activityController = controller
  const operation = ++activityRequest
  const session = getSessionGeneration()
  const days = period.value
  activityLoading.value = true
  activityError.value = ''
  try {
    const response = await getMyActivity(days, controller.signal)
    if (
      destroyed ||
      operation !== activityRequest ||
      session !== getSessionGeneration() ||
      period.value !== days
    )
      return
    activity.value = response
  } catch (cause) {
    if (
      cause instanceof ApiAbortError ||
      destroyed ||
      operation !== activityRequest ||
      session !== getSessionGeneration() ||
      period.value !== days
    )
      return
    activity.value = []
    activityError.value =
      cause instanceof ApiError ? cause.message : 'Не удалось загрузить активность.'
  } finally {
    if (
      !destroyed &&
      operation === activityRequest &&
      session === getSessionGeneration() &&
      period.value === days
    )
      activityLoading.value = false
  }
}

onMounted(() => void loadStatistics())
watch(period, () => void loadActivity(), { immediate: true })
onBeforeUnmount(() => {
  destroyed = true
  statisticsRequest += 1
  activityRequest += 1
  statisticsController?.abort()
  activityController?.abort()
})
</script>

<template>
  <section class="space-y-6">
    <div>
      <p class="text-sm font-semibold uppercase tracking-wider text-brand">Результаты обучения</p>
      <h1 class="mt-2 text-3xl font-bold text-ink">Моя статистика</h1>
      <p class="mt-2 text-muted">Показатели рассчитаны по завершённым попыткам на сервере.</p>
    </div>

    <LoadingState v-if="statisticsLoading" />
    <ErrorState v-else-if="statisticsError" :message="statisticsError" :retry="loadStatistics" />
    <template v-else-if="statistics">
      <div class="grid gap-4 lg:grid-cols-3">
        <section class="rounded-app border border-line bg-surface p-5 shadow-sm lg:col-span-2">
          <h2 class="text-lg font-semibold text-ink">Общие результаты</h2>
          <dl class="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <div>
              <dt class="text-sm text-muted">Всего попыток</dt>
              <dd class="mt-1 text-2xl font-bold text-ink">{{ statistics.totalAttempts }}</dd>
            </div>
            <div>
              <dt class="text-sm text-muted">Тренировок завершено</dt>
              <dd class="mt-1 text-2xl font-bold text-ink">
                {{ statistics.completedTrainingCount }}
              </dd>
            </div>
            <div>
              <dt class="text-sm text-muted">Правильных ответов</dt>
              <dd class="mt-1 text-2xl font-bold text-success">{{ statistics.correctAnswers }}</dd>
            </div>
            <div>
              <dt class="text-sm text-muted">Неправильных ответов</dt>
              <dd class="mt-1 text-2xl font-bold text-danger">{{ statistics.wrongAnswers }}</dd>
            </div>
          </dl>
          <p
            v-if="statistics.correctAnswers + statistics.wrongAnswers === 0"
            class="mt-5 border-t border-line pt-4 text-sm text-muted"
          >
            Пока нет отвеченных вопросов.
          </p>
          <p v-else class="mt-5 border-t border-line pt-4 text-sm text-muted">
            Доля правильных ответов:
            <strong class="text-ink">{{ percentage(statistics.correctAnswerPercentage) }}</strong>
          </p>
        </section>

        <section class="rounded-app border border-line bg-surface p-5 shadow-sm">
          <h2 class="text-lg font-semibold text-ink">Подготовленные билеты</h2>
          <template v-if="statistics.totalPreparedTickets > 0">
            <p class="mt-3 text-3xl font-bold text-brand">
              {{ percentage(statistics.preparedTicketsPercentage) }}
            </p>
            <p class="mt-1 text-sm text-muted">
              Пройдено {{ statistics.completedPreparedTickets }} из
              {{ statistics.totalPreparedTickets }}
            </p>
            <div
              class="mt-4 h-3 overflow-hidden rounded-full bg-canvas"
              role="progressbar"
              aria-label="Прогресс прохождения подготовленных билетов"
              :aria-valuenow="statistics.preparedTicketsPercentage"
              aria-valuemin="0"
              aria-valuemax="100"
            >
              <div
                class="h-full rounded-full bg-brand"
                :style="{ width: progressWidth(statistics.preparedTicketsPercentage) }"
              />
            </div>
          </template>
          <p v-else class="mt-3 text-sm text-muted">Подготовленные билеты пока недоступны.</p>
          <RouterLink
            class="mt-4 inline-flex text-sm font-semibold text-secondary hover:underline"
            :to="{ name: 'cashier-tickets', query: { isCompleted: 'false' } }"
            >К непройденным билетам</RouterLink
          >
        </section>
      </div>

      <section class="rounded-app border border-line bg-surface p-5 shadow-sm">
        <h2 class="text-lg font-semibold text-ink">Экзамены</h2>
        <p v-if="statistics.finishedExamCount === 0" class="mt-3 text-sm text-muted">
          Завершённых экзаменов пока нет.
        </p>
        <dl v-else class="mt-4 grid gap-4 sm:grid-cols-4">
          <div>
            <dt class="text-sm text-muted">Завершено</dt>
            <dd class="mt-1 text-2xl font-bold text-ink">{{ statistics.finishedExamCount }}</dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Сдано</dt>
            <dd class="mt-1 text-2xl font-bold text-success">{{ statistics.passedExamCount }}</dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Не сдано</dt>
            <dd class="mt-1 text-2xl font-bold text-danger">{{ statistics.failedExamCount }}</dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Успешность</dt>
            <dd class="mt-1 text-2xl font-bold text-secondary">
              {{ percentage(statistics.examPassPercentage) }}
            </dd>
          </div>
        </dl>
      </section>
    </template>

    <section class="rounded-app border border-line bg-surface p-5 shadow-sm">
      <div class="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 class="text-lg font-semibold text-ink">Активность по дням</h2>
          <p class="mt-1 text-sm text-muted">
            Входы показаны отдельно от завершённых тренировок и экзаменов.
          </p>
        </div>
        <label class="text-sm font-semibold text-ink"
          >Период
          <select v-model.number="period" class="app-input mt-1 w-auto" :disabled="activityLoading">
            <option :value="7">7 дней</option>
            <option :value="30">30 дней</option>
            <option :value="90">90 дней</option>
          </select>
        </label>
      </div>
      <div class="mt-5">
        <LoadingState v-if="activityLoading" />
        <ErrorState v-else-if="activityError" :message="activityError" :retry="loadActivity" />
        <ActivityChart v-else :items="activity" />
      </div>
    </section>
  </section>
</template>
