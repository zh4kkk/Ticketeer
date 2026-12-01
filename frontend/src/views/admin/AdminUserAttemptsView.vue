<script setup lang="ts">
import { onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter, type LocationQueryRaw } from 'vue-router'
import { getAdminUserAttempts } from '@/api/statistics'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import AttemptStatusLabel from '@/components/AttemptStatusLabel.vue'
import CatalogPagination from '@/components/CatalogPagination.vue'
import EmptyState from '@/components/EmptyState.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { AttemptKind, AttemptSource, AttemptStatus, PagedResponse } from '@/types/api'
import type { AttemptHistoryItem } from '@/types/attempts'
import { attemptKindLabel, attemptSourceLabel, attemptTitle } from '@/utils/attempts'
import { historyQuery, parseEnumValue, parsePage, parsePositiveInt } from '@/utils/routeQuery'

const route = useRoute()
const router = useRouter()
const pageSize = 20
const result = ref<PagedResponse<AttemptHistoryItem> | null>(null)
const loading = ref(false)
const error = ref('')
const kind = ref('')
const source = ref('')
const status = ref('')
let controller: AbortController | null = null
let requestId = 0
let destroyed = false

function state(): {
  userId?: number
  page: number
  kind?: AttemptKind
  source?: AttemptSource
  status?: AttemptStatus
} {
  return {
    userId: parsePositiveInt(route.params.id),
    page: parsePage(route.query.page, pageSize),
    kind: parseEnumValue(route.query.kind, [0, 1] as const),
    source: parseEnumValue(route.query.source, [0, 1] as const),
    status: parseEnumValue(route.query.status, [0, 1, 2, 3] as const),
  }
}

function query(current = state()): LocationQueryRaw {
  return historyQuery({
    page: current.page > 1 ? String(current.page) : undefined,
    kind: current.kind !== undefined ? String(current.kind) : undefined,
    source: current.source !== undefined ? String(current.source) : undefined,
    status: current.status !== undefined ? String(current.status) : undefined,
  })
}

async function load(): Promise<void> {
  controller?.abort()
  const operation = ++requestId
  const session = getSessionGeneration()
  const current = state()
  result.value = null
  error.value = ''
  if (current.userId === undefined) {
    error.value = 'Некорректный идентификатор сотрудника.'
    loading.value = false
    return
  }
  const request = new AbortController()
  controller = request
  loading.value = true
  try {
    const response = await getAdminUserAttempts(current.userId, {
      page: current.page,
      pageSize,
      kind: current.kind,
      source: current.source,
      status: current.status,
      signal: request.signal,
    })
    if (destroyed || operation !== requestId || session !== getSessionGeneration()) return
    result.value = response
    const lastPage = Math.max(1, Math.ceil(response.totalCount / pageSize))
    if (current.page > lastPage)
      await router.replace({
        name: 'admin-user-attempts',
        params: { id: current.userId },
        query: query({ ...current, page: lastPage }),
      })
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
        ? 'Кассир не найден.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось загрузить историю.'
  } finally {
    if (!destroyed && operation === requestId && session === getSessionGeneration())
      loading.value = false
  }
}

function applyFilters(): void {
  const userId = parsePositiveInt(route.params.id)
  if (!userId) return
  void router.push({
    name: 'admin-user-attempts',
    params: { id: userId },
    query: {
      ...(kind.value !== '' ? { kind: kind.value } : {}),
      ...(source.value !== '' ? { source: source.value } : {}),
      ...(status.value !== '' ? { status: status.value } : {}),
    },
  })
}
function resetFilters(): void {
  kind.value = ''
  source.value = ''
  status.value = ''
  const userId = parsePositiveInt(route.params.id)
  if (userId) void router.push({ name: 'admin-user-attempts', params: { id: userId } })
}
function changePage(page: number): void {
  const current = state()
  if (current.userId)
    void router.push({
      name: 'admin-user-attempts',
      params: { id: current.userId },
      query: query({ ...current, page }),
    })
}
function formatDate(value: string | null): string {
  return value ? new Date(value).toLocaleString('ru-RU') : '—'
}

watch(
  () => route.fullPath,
  () => {
    const current = state()
    kind.value = current.kind?.toString() ?? ''
    source.value = current.source?.toString() ?? ''
    status.value = current.status?.toString() ?? ''
    void load()
  },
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
        :to="{ name: 'admin-user-statistics', params: { id: route.params.id } }"
        >← К статистике сотрудника</RouterLink
      >
      <h1 class="mt-2 text-3xl font-bold">История попыток сотрудника</h1>
    </div>
    <form
      class="grid gap-4 rounded-app border border-line bg-surface p-4 md:grid-cols-3"
      @submit.prevent="applyFilters"
    >
      <label class="text-sm font-semibold"
        >Вид<select v-model="kind" class="app-input mt-2">
          <option value="">Все попытки</option>
          <option value="0">Тренировки</option>
          <option value="1">Экзамены</option>
        </select></label
      >
      <label class="text-sm font-semibold"
        >Источник<select v-model="source" class="app-input mt-2">
          <option value="">Все варианты</option>
          <option value="0">Подготовленные</option>
          <option value="1">Случайные</option>
        </select></label
      >
      <label class="text-sm font-semibold"
        >Статус<select v-model="status" class="app-input mt-2">
          <option value="">Все статусы</option>
          <option value="0">В процессе</option>
          <option value="1">Завершённые</option>
          <option value="2">Не сданные</option>
          <option value="3">С истёкшим временем</option>
        </select></label
      >
      <div class="flex gap-3 md:col-span-3">
        <button type="submit" class="app-button">Применить</button
        ><button type="button" class="app-button-secondary" @click="resetFilters">Сбросить</button>
      </div>
    </form>
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error" :message="error" :retry="load" />
    <EmptyState
      v-else-if="!result || !result.items.length"
      message="Попытки по выбранным условиям не найдены."
    />
    <div v-else class="space-y-4">
      <article
        v-for="attempt in result.items"
        :key="attempt.id"
        class="rounded-app border border-line bg-surface p-5"
      >
        <div class="flex flex-wrap items-start justify-between gap-3">
          <div>
            <p class="text-sm font-semibold text-brand">{{ attemptKindLabel(attempt.kind) }}</p>
            <h2 class="mt-1 text-lg font-semibold">{{ attemptTitle(attempt) }}</h2>
            <p class="mt-1 text-sm text-muted">{{ attemptSourceLabel(attempt.source) }}</p>
          </div>
          <AttemptStatusLabel :attempt="attempt" />
        </div>
        <dl class="mt-4 grid gap-3 text-sm sm:grid-cols-2 lg:grid-cols-4">
          <div>
            <dt class="text-muted">Начало</dt>
            <dd>{{ formatDate(attempt.startedAt) }}</dd>
          </div>
          <div>
            <dt class="text-muted">Завершение</dt>
            <dd>{{ formatDate(attempt.finishedAt) }}</dd>
          </div>
          <div>
            <dt class="text-muted">Ответы</dt>
            <dd>
              {{ attempt.correctAnswers + attempt.wrongAnswers }} из {{ attempt.questionCount }}
            </dd>
          </div>
          <div>
            <dt class="text-muted">Результат</dt>
            <dd>{{ attempt.correctAnswers }} правильно · {{ attempt.wrongAnswers }} ошибок</dd>
          </div>
        </dl>
        <RouterLink
          class="mt-4 inline-flex text-sm font-semibold text-secondary hover:underline"
          :to="{
            name: 'admin-attempt-detail',
            params: { userId: route.params.id, attemptId: attempt.id },
            query: historyQuery(route.query),
          }"
          >Подробнее</RouterLink
        >
      </article>
      <CatalogPagination
        :page="result.page"
        :page-size="result.pageSize"
        :total-count="result.totalCount"
        :disabled="loading"
        @change="changePage"
      />
    </div>
  </section>
</template>
