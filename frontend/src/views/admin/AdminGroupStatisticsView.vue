<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import { getAdminGroupStatisticsById } from '@/api/statistics'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { GroupStatisticsResponse } from '@/types/admin'
import { parsePositiveInt } from '@/utils/routeQuery'

const route = useRoute()
const id = computed(() => parsePositiveInt(route.params.id))
const group = ref<GroupStatisticsResponse | null>(null)
const loading = ref(false)
const error = ref('')
let controller: AbortController | null = null
let requestId = 0
let destroyed = false

async function load(): Promise<void> {
  controller?.abort()
  const operation = ++requestId
  const session = getSessionGeneration()
  const groupId = id.value
  group.value = null
  error.value = ''
  loading.value = false
  if (!groupId) {
    error.value = 'Некорректный идентификатор группы.'
    return
  }
  const request = new AbortController()
  controller = request
  loading.value = true
  try {
    const response = await getAdminGroupStatisticsById(groupId, request.signal)
    if (
      destroyed ||
      operation !== requestId ||
      session !== getSessionGeneration() ||
      id.value !== groupId
    )
      return
    group.value = response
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
        ? 'Группа не найдена.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось загрузить статистику группы.'
  } finally {
    if (!destroyed && operation === requestId && session === getSessionGeneration())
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
  <section class="space-y-5">
    <div>
      <RouterLink
        class="text-sm font-semibold text-secondary hover:underline"
        :to="{ name: 'admin-statistics' }"
        >← К общей статистике</RouterLink
      >
      <h1 class="mt-2 text-3xl font-bold">
        {{ group ? `Статистика группы «${group.name}»` : 'Статистика группы' }}
      </h1>
    </div>
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error" :message="error" :retry="load" />
    <template v-else-if="group">
      <div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <div
          v-for="item in [
            { l: 'Сотрудники', v: group.currentEmployeeCount },
            { l: 'Активные', v: group.currentActiveEmployeeCount },
            { l: 'Тренировки', v: group.completedTrainingCount },
            { l: 'Экзамены', v: group.finishedExamCount },
            { l: 'Сдано экзаменов', v: group.passedExamCount },
            { l: 'Не сдано', v: group.failedExamCount },
            {
              l: 'Правильные / неправильные',
              v: `${group.correctAnswers} / ${group.wrongAnswers}`,
            },
            { l: 'Доля правильных ответов', v: `${group.correctAnswerPercentage}%` },
            { l: 'Успешность экзаменов', v: `${group.examPassPercentage}%` },
          ]"
          :key="item.l"
          class="rounded-app border border-line bg-surface p-4"
        >
          <b class="block text-2xl">{{ item.v }}</b
          ><span class="text-sm text-muted">{{ item.l }}</span>
        </div>
      </div>
      <RouterLink
        class="app-button-secondary"
        :to="{ name: 'admin-statistics', query: { groupId: group.id } }"
        >Сотрудники этой группы</RouterLink
      >
    </template>
  </section>
</template>
