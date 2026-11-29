<script setup lang="ts">
import { onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter, type LocationQueryRaw } from 'vue-router'
import { getAttemptHistory } from '@/api/attempts'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import AttemptStatusLabel from '@/components/AttemptStatusLabel.vue'
import CatalogPagination from '@/components/CatalogPagination.vue'
import EmptyState from '@/components/EmptyState.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { AttemptKind, AttemptSource, AttemptStatus, PagedResponse } from '@/types/api'
import type { AttemptHistoryItem } from '@/types/attempts'
import { AttemptStatusValue } from '@/types/attempts'
import { attemptKindLabel, attemptSourceLabel, attemptTitle } from '@/utils/attempts'
import { historyQuery, parseEnumValue, parsePage } from '@/utils/routeQuery'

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

function routeState(): {
  page: number
  kind?: AttemptKind
  source?: AttemptSource
  status?: AttemptStatus
} {
  return {
    page: parsePage(route.query.page, pageSize),
    kind: parseEnumValue(route.query.kind, [0, 1] as const),
    source: parseEnumValue(route.query.source, [0, 1] as const),
    status: parseEnumValue(route.query.status, [0, 1, 2, 3] as const),
  }
}

function normalizedQuery(state = routeState()): LocationQueryRaw {
  return {
    ...(state.page > 1 ? { page: String(state.page) } : {}),
    ...(state.kind !== undefined ? { kind: String(state.kind) } : {}),
    ...(state.source !== undefined ? { source: String(state.source) } : {}),
    ...(state.status !== undefined ? { status: String(state.status) } : {}),
  }
}

function queryKey(query: LocationQueryRaw): string {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query)) {
    if (Array.isArray(value)) {
      for (const item of value) if (item !== null) params.append(key, String(item))
    } else if (value !== null) {
      params.append(key, String(value))
    }
  }
  return params.toString()
}

async function load(): Promise<void> {
  controller?.abort()
  controller = null
  const operation = ++requestId
  const session = getSessionGeneration()
  if (destroyed) return
  const state = routeState()
  const normalized = normalizedQuery(state)
  if (queryKey(normalized) !== queryKey(route.query as LocationQueryRaw)) {
    try {
      await router.replace({ name: 'cashier-history', query: normalized })
    } catch (cause) {
      if (destroyed || operation !== requestId || session !== getSessionGeneration()) return
      error.value = cause instanceof Error ? cause.message : 'Не удалось обновить адрес страницы.'
      loading.value = false
      return
    }
    if (destroyed || operation !== requestId || session !== getSessionGeneration()) return
    return
  }
  const currentController = new AbortController()
  controller = currentController
  loading.value = true
  error.value = ''
  try {
    const response = await getAttemptHistory({
      ...state,
      pageSize,
      signal: currentController.signal,
    })
    if (destroyed || operation !== requestId || session !== getSessionGeneration()) return
    result.value = response
    const lastPage = Math.max(1, Math.ceil(response.totalCount / pageSize))
    if (state.page > lastPage) {
      await router.replace({
        name: 'cashier-history',
        query: normalizedQuery({ ...state, page: lastPage }),
      })
    }
  } catch (cause) {
    if (
      cause instanceof ApiAbortError ||
      destroyed ||
      operation !== requestId ||
      session !== getSessionGeneration()
    )
      return
    result.value = null
    error.value = cause instanceof ApiError ? cause.message : 'Не удалось загрузить историю.'
  } finally {
    if (!destroyed && operation === requestId && session === getSessionGeneration())
      loading.value = false
  }
}

function applyFilters(): void {
  void router.push({
    name: 'cashier-history',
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
  void router.push({ name: 'cashier-history' })
}

function changePage(page: number): void {
  const state = routeState()
  void router.push({ name: 'cashier-history', query: normalizedQuery({ ...state, page }) })
}

function formatDate(value: string | null): string {
  return value ? new Date(value).toLocaleString('ru-RU') : '—'
}

watch(
  () => route.fullPath,
  () => {
    const state = routeState()
    kind.value = state.kind?.toString() ?? ''
    source.value = state.source?.toString() ?? ''
    status.value = state.status?.toString() ?? ''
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
  <section class="space-y-6">
    <div>
      <p class="text-sm font-semibold uppercase tracking-wider text-brand">Обучение</p>
      <h1 class="mt-2 text-3xl font-bold text-ink">История попыток</h1>
      <p class="mt-2 text-muted">Все ваши тренировки и экзамены.</p>
    </div>

    <form
      class="grid gap-4 rounded-app border border-line bg-surface p-4 shadow-sm md:grid-cols-3"
      @submit.prevent="applyFilters"
    >
      <label class="text-sm font-semibold text-ink">
        Вид
        <select v-model="kind" class="app-input mt-2">
          <option value="">Все попытки</option>
          <option value="0">Тренировки</option>
          <option value="1">Экзамены</option>
        </select>
      </label>
      <label class="text-sm font-semibold text-ink">
        Источник
        <select v-model="source" class="app-input mt-2">
          <option value="">Все варианты</option>
          <option value="0">Подготовленные</option>
          <option value="1">Случайные</option>
        </select>
      </label>
      <label class="text-sm font-semibold text-ink">
        Статус
        <select v-model="status" class="app-input mt-2">
          <option value="">Все статусы</option>
          <option value="0">В процессе</option>
          <option value="1">Завершённые</option>
          <option value="2">Не сданные</option>
          <option value="3">С истёкшим временем</option>
        </select>
      </label>
      <div class="flex flex-wrap gap-3 md:col-span-3">
        <button
          class="rounded-app bg-brand px-4 py-2.5 text-sm font-semibold text-white hover:bg-brand-hover"
          type="submit"
        >
          Применить
        </button>
        <button
          class="rounded-app border border-line bg-surface px-4 py-2.5 text-sm font-semibold text-ink hover:bg-canvas"
          type="button"
          @click="resetFilters"
        >
          Сбросить
        </button>
      </div>
    </form>

    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error" :message="error" :retry="load" />
    <EmptyState
      v-else-if="!result || result.items.length === 0"
      message="Попытки по выбранным условиям не найдены."
    />
    <div v-else class="space-y-4">
      <article
        v-for="attempt in result.items"
        :key="attempt.id"
        class="rounded-app border border-line bg-surface p-5 shadow-sm"
      >
        <div class="flex flex-wrap items-start justify-between gap-3">
          <div class="min-w-0">
            <p class="text-sm font-semibold text-brand">{{ attemptKindLabel(attempt.kind) }}</p>
            <h2 class="mt-1 break-words text-lg font-semibold text-ink">
              {{ attemptTitle(attempt) }}
            </h2>
            <p class="mt-1 text-sm text-muted">{{ attemptSourceLabel(attempt.source) }}</p>
          </div>
          <AttemptStatusLabel :attempt="attempt" />
        </div>
        <dl class="mt-4 grid gap-x-5 gap-y-3 text-sm sm:grid-cols-2 lg:grid-cols-4">
          <div>
            <dt class="text-muted">Начало</dt>
            <dd class="mt-1 font-medium text-ink">{{ formatDate(attempt.startedAt) }}</dd>
          </div>
          <div>
            <dt class="text-muted">Завершение</dt>
            <dd class="mt-1 font-medium text-ink">{{ formatDate(attempt.finishedAt) }}</dd>
          </div>
          <div>
            <dt class="text-muted">Ответы</dt>
            <dd class="mt-1 font-medium text-ink">
              {{ attempt.correctAnswers + attempt.wrongAnswers }} из {{ attempt.questionCount }}
            </dd>
          </div>
          <div>
            <dt class="text-muted">Результат</dt>
            <dd class="mt-1 font-medium text-ink">
              {{ attempt.correctAnswers }} правильно · {{ attempt.wrongAnswers }} ошибок
            </dd>
          </div>
        </dl>
        <RouterLink
          class="mt-4 inline-flex text-sm font-semibold text-secondary hover:underline"
          :to="{
            name:
              attempt.status === AttemptStatusValue.InProgress
                ? 'cashier-attempt'
                : 'cashier-attempt-result',
            params: { id: attempt.id },
            query: historyQuery(route.query),
          }"
          >{{
            attempt.status === AttemptStatusValue.InProgress ? 'Продолжить' : 'Посмотреть результат'
          }}</RouterLink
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
