<script setup lang="ts">
import { onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { getCatalogExams } from '@/api/catalog'
import { startRandomExam } from '@/api/attempts'
import { ApiAbortError, ApiError } from '@/api/http'
import EmptyState from '@/components/EmptyState.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import Pagination from '@/components/CatalogPagination.vue'
import type { CatalogExamResponse } from '@/types/catalog'
import type { PagedResponse } from '@/types/api'
import { parsePage, parseSearch } from '@/utils/routeQuery'
import { getSessionGeneration } from '@/api/session'
import { isUncertainMutationError } from '@/utils/attempts'
const route = useRoute()
const router = useRouter()
const pageSize = 20
const search = ref('')
const result = ref<PagedResponse<CatalogExamResponse> | null>(null)
const loading = ref(false)
const error = ref('')
const startingRandom = ref(false)
const randomError = ref('')
const randomUncertain = ref(false)
let controller: AbortController | null = null
let requestId = 0
let startRequestId = 0
let destroyed = false
function formatTime(seconds: number): string {
  if (seconds < 60) return `${seconds} сек.`
  const minutes = Math.floor(seconds / 60)
  const rest = seconds % 60
  return rest ? `${minutes} мин. ${rest} сек.` : `${minutes} мин.`
}
const q = () => parseSearch(route.query.search)
const page = () => parsePage(route.query.page, pageSize)
const msg = (e: unknown) => (e instanceof ApiError ? e.message : 'Не удалось загрузить экзамены.')
async function load() {
  controller?.abort()
  controller = new AbortController()
  const id = ++requestId
  loading.value = true
  error.value = ''
  try {
    const p = page()
    const response = await getCatalogExams({
      search: q(),
      page: p,
      pageSize,
      signal: controller.signal,
    })
    if (id !== requestId) return
    result.value = response
    const max = Math.max(1, Math.ceil(response.totalCount / pageSize))
    if (p > max) void router.replace({ query: { ...route.query, page: String(max) } })
  } catch (e) {
    if (e instanceof ApiAbortError || id !== requestId) return
    error.value = msg(e)
    result.value = null
  } finally {
    if (id === requestId) loading.value = false
  }
}
function apply() {
  const s = search.value.trim().slice(0, 200)
  void router.push({ name: 'cashier-exams', query: s ? { search: s } : {} })
}
function resetSearch(): void {
  search.value = ''
  apply()
}
async function startRandom(): Promise<void> {
  if (startingRandom.value) return
  if (
    !window.confirm(
      'Начать случайный экзамен? 10 вопросов, 20 минут и не более двух ошибок. Время продолжит идти после обновления страницы.',
    )
  )
    return
  const operation = ++startRequestId
  const operationSession = getSessionGeneration()
  startingRandom.value = true
  randomError.value = ''
  randomUncertain.value = false
  try {
    const response = await startRandomExam()
    if (destroyed || operation !== startRequestId || operationSession !== getSessionGeneration())
      return
    await router.push({ name: 'cashier-attempt', params: { id: response.id } })
  } catch (e) {
    if (destroyed || operation !== startRequestId || operationSession !== getSessionGeneration())
      return
    randomUncertain.value = isUncertainMutationError(e)
    randomError.value = randomUncertain.value
      ? 'Ответ сервера не подтверждён. Попытка могла быть создана — проверьте историю перед повторным запуском.'
      : e instanceof ApiError
        ? e.message
        : 'Не удалось начать случайный экзамен.'
  } finally {
    if (!destroyed && operation === startRequestId && operationSession === getSessionGeneration())
      startingRandom.value = false
  }
}
function changePage(p: number) {
  if (result.value && p >= 1 && p <= Math.ceil(result.value.totalCount / pageSize))
    void router.push({ query: { ...route.query, page: String(p) } })
}
watch(
  () => route.query,
  () => {
    startRequestId += 1
    startingRandom.value = false
    randomError.value = ''
    randomUncertain.value = false
    search.value = q()
    void load()
  },
  { immediate: true },
)
onBeforeUnmount(() => {
  destroyed = true
  startRequestId += 1
  requestId += 1
  controller?.abort()
})
</script>
<template>
  <section class="space-y-6">
    <div>
      <p class="text-sm font-semibold uppercase tracking-wider text-brand">Проверка знаний</p>
      <h1 class="mt-2 text-3xl font-bold text-ink">Экзамены</h1>
      <p class="mt-2 text-muted">Подготовленные экзамены с правилами прохождения.</p>
    </div>
    <form class="flex flex-col gap-3 sm:flex-row" @submit.prevent="apply">
      <label class="sr-only" for="exam-search">Поиск экзаменов</label
      ><input
        id="exam-search"
        v-model="search"
        class="app-input"
        maxlength="200"
        placeholder="Поиск экзаменов"
      /><button
        class="rounded-app bg-brand px-4 py-2.5 text-sm font-semibold text-white hover:bg-brand-hover"
        type="submit"
      >
        Найти</button
      ><button
        v-if="search"
        class="rounded-app border border-line bg-surface px-4 py-2.5 text-sm font-semibold text-ink hover:bg-canvas"
        type="button"
        @click="resetSearch"
      >
        Сбросить
      </button>
    </form>
    <div class="rounded-app border border-secondary bg-secondary-soft p-4">
      <h2 class="font-semibold text-secondary">Случайный экзамен</h2>
      <p class="mt-1 text-sm text-secondary">10 вопросов, 20 минут и не более двух ошибок.</p>
      <button
        class="mt-3 rounded-app bg-brand px-4 py-2.5 text-sm font-semibold text-white hover:bg-brand-hover"
        type="button"
        :disabled="startingRandom"
        @click="startRandom"
      >
        {{ startingRandom ? 'Запуск…' : 'Начать случайный экзамен' }}
      </button>
      <p v-if="randomError" class="mt-2 text-sm text-danger">{{ randomError }}</p>
      <RouterLink
        v-if="randomUncertain"
        class="mt-2 inline-flex text-sm font-semibold text-secondary hover:underline"
        :to="{ name: 'cashier-history', query: { status: '0' } }"
        >Проверить незавершённые попытки</RouterLink
      >
    </div>
    <LoadingState v-if="loading" /><ErrorState
      v-else-if="error"
      :message="error"
      :retry="load"
    /><EmptyState
      v-else-if="!result || result.items.length === 0"
      message="Экзамены по заданным условиям не найдены."
    />
    <div v-else class="space-y-3">
      <RouterLink
        v-for="exam in result.items"
        :key="exam.id"
        class="block rounded-app border border-line bg-surface p-5 shadow-sm transition hover:border-brand"
        :to="{ name: 'cashier-exam-detail', params: { id: exam.id }, query: route.query }"
        ><h2 class="text-lg font-semibold text-ink">{{ exam.title }}</h2>
        <p v-if="exam.description" class="mt-2 text-sm text-muted">{{ exam.description }}</p>
        <div class="mt-3 flex flex-wrap gap-x-5 gap-y-1 text-sm text-muted">
          <span>Вопросов: {{ exam.questionCount }}</span
          ><span>Время: {{ formatTime(exam.timeLimitSeconds) }}</span
          ><span>Допустимо ошибок: {{ exam.maxWrongAnswers }}</span>
        </div></RouterLink
      ><Pagination
        :page="result.page"
        :page-size="result.pageSize"
        :total-count="result.totalCount"
        @change="changePage"
      />
    </div>
  </section>
</template>
