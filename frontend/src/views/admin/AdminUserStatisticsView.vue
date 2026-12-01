<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import { getAdminUserActivity, getAdminUserStatisticsById } from '@/api/statistics'
import ActivityChart from '@/components/statistics/ActivityChart.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { UserStatisticsResponse } from '@/types/admin'
import type { ActivityResponse } from '@/types/statistics'
import { parsePositiveInt } from '@/utils/routeQuery'

const route = useRoute()
const id = computed(() => parsePositiveInt(route.params.id))
const user = ref<UserStatisticsResponse | null>(null)
const activity = ref<ActivityResponse[]>([])
const days = ref<7 | 30 | 90>(30)
const statisticsLoading = ref(false)
const activityLoading = ref(false)
const statisticsError = ref('')
const activityError = ref('')
let statisticsController: AbortController | null = null
let activityController: AbortController | null = null
let statisticsRequest = 0
let activityRequest = 0
let destroyed = false

function percentage(value: number): string {
  return `${new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 2 }).format(value)}%`
}

async function loadStatistics(): Promise<void> {
  statisticsController?.abort()
  const operation = ++statisticsRequest
  const session = getSessionGeneration()
  const userId = id.value
  user.value = null
  statisticsError.value = ''
  statisticsLoading.value = false
  if (!userId) {
    statisticsError.value = 'Некорректный идентификатор сотрудника.'
    return
  }
  const request = new AbortController()
  statisticsController = request
  statisticsLoading.value = true
  try {
    const response = await getAdminUserStatisticsById(userId, request.signal)
    if (
      destroyed ||
      operation !== statisticsRequest ||
      session !== getSessionGeneration() ||
      id.value !== userId
    )
      return
    user.value = response
  } catch (cause) {
    if (
      cause instanceof ApiAbortError ||
      destroyed ||
      operation !== statisticsRequest ||
      session !== getSessionGeneration()
    )
      return
    statisticsError.value =
      cause instanceof ApiError && cause.status === 404
        ? 'Кассир не найден.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось загрузить статистику.'
  } finally {
    if (!destroyed && operation === statisticsRequest && session === getSessionGeneration())
      statisticsLoading.value = false
  }
}

async function loadActivity(): Promise<void> {
  activityController?.abort()
  const operation = ++activityRequest
  const session = getSessionGeneration()
  const userId = id.value
  const period = days.value
  activity.value = []
  activityError.value = ''
  activityLoading.value = false
  if (!userId) {
    activityError.value = 'Некорректный идентификатор сотрудника.'
    return
  }
  const request = new AbortController()
  activityController = request
  activityLoading.value = true
  try {
    const response = await getAdminUserActivity(userId, period, request.signal)
    if (
      destroyed ||
      operation !== activityRequest ||
      session !== getSessionGeneration() ||
      id.value !== userId ||
      days.value !== period
    )
      return
    activity.value = response
  } catch (cause) {
    if (
      cause instanceof ApiAbortError ||
      destroyed ||
      operation !== activityRequest ||
      session !== getSessionGeneration()
    )
      return
    activityError.value =
      cause instanceof ApiError && cause.status === 404
        ? 'Кассир не найден.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось загрузить активность.'
  } finally {
    if (
      !destroyed &&
      operation === activityRequest &&
      session === getSessionGeneration() &&
      days.value === period
    )
      activityLoading.value = false
  }
}

watch(
  id,
  () => {
    void loadStatistics()
    void loadActivity()
  },
  { immediate: true },
)
watch(days, () => void loadActivity())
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
      <RouterLink
        class="text-sm font-semibold text-secondary hover:underline"
        :to="{ name: 'admin-statistics' }"
        >← К общей статистике</RouterLink
      >
      <h1 class="mt-2 text-3xl font-bold">Статистика сотрудника</h1>
    </div>
    <LoadingState v-if="statisticsLoading" />
    <ErrorState v-else-if="statisticsError" :message="statisticsError" :retry="loadStatistics" />
    <template v-else-if="user">
      <section class="rounded-app border border-line bg-surface p-5">
        <h2 class="text-xl font-semibold">{{ user.fullName }}</h2>
        <p class="text-sm text-muted">
          {{ user.login }} · {{ user.groupName || 'Без группы' }} ·
          {{ user.isActive ? 'Активен' : 'Деактивирован' }}
        </p>
        <dl class="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <div>
            <dt class="text-sm text-muted">Всего попыток</dt>
            <dd class="text-2xl font-bold">{{ user.statistics.totalAttempts }}</dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Тренировок завершено</dt>
            <dd class="text-2xl font-bold">{{ user.statistics.completedTrainingCount }}</dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Экзаменов завершено</dt>
            <dd class="text-2xl font-bold">{{ user.statistics.finishedExamCount }}</dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Сдано / не сдано</dt>
            <dd class="text-2xl font-bold">
              {{ user.statistics.passedExamCount }} / {{ user.statistics.failedExamCount }}
            </dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Правильные ответы</dt>
            <dd class="text-2xl font-bold text-success">{{ user.statistics.correctAnswers }}</dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Неправильные ответы</dt>
            <dd class="text-2xl font-bold text-danger">{{ user.statistics.wrongAnswers }}</dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Доля правильных</dt>
            <dd class="text-2xl font-bold">
              {{
                user.statistics.correctAnswers + user.statistics.wrongAnswers
                  ? percentage(user.statistics.correctAnswerPercentage)
                  : 'Нет ответов'
              }}
            </dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Успешность экзаменов</dt>
            <dd class="text-2xl font-bold">
              {{
                user.statistics.finishedExamCount
                  ? percentage(user.statistics.examPassPercentage)
                  : 'Нет экзаменов'
              }}
            </dd>
          </div>
          <div>
            <dt class="text-sm text-muted">Подготовленные билеты</dt>
            <dd class="text-2xl font-bold">
              {{ user.statistics.completedPreparedTickets }} из
              {{ user.statistics.totalPreparedTickets }}
            </dd>
            <p class="text-sm text-muted">
              {{ percentage(user.statistics.preparedTicketsPercentage) }}
            </p>
          </div>
        </dl>
        <RouterLink
          class="app-button-secondary mt-4"
          :to="{ name: 'admin-user-attempts', params: { id: user.userId } }"
          >История попыток</RouterLink
        >
      </section>
    </template>
    <section class="rounded-app border border-line bg-surface p-5">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <h2 class="text-xl font-semibold">Активность</h2>
        <select
          v-model.number="days"
          class="app-input max-w-32"
          aria-label="Период активности"
          :disabled="activityLoading"
        >
          <option :value="7">7 дней</option>
          <option :value="30">30 дней</option>
          <option :value="90">90 дней</option>
        </select>
      </div>
      <LoadingState v-if="activityLoading" />
      <ErrorState v-else-if="activityError" :message="activityError" :retry="loadActivity" />
      <ActivityChart v-else :items="activity" />
    </section>
  </section>
</template>
