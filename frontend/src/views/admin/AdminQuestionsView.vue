<script setup lang="ts">
import { onBeforeUnmount, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { questionsApi, topicsApi } from '@/api/admin'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import AppAlert from '@/components/AppAlert.vue'
import AppButton from '@/components/AppButton.vue'
import EmptyState from '@/components/EmptyState.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { QuestionListResponse, TopicResponse } from '@/types/admin'
import { isUncertainMutationError } from '@/utils/attempts'
import { parsePositiveInt } from '@/utils/routeQuery'

const route = useRoute()
const items = ref<QuestionListResponse[]>([])
const topics = ref<TopicResponse[]>([])
const loading = ref(false)
const loaded = ref(false)
const deletingId = ref<number | null>(null)
const error = ref('')
const success = ref('')
const search = ref('')
const topicId = ref<number | undefined>()
let controller: AbortController | null = null
let lifecycle = 0
let loadRequest = 0
let deletionRequest = 0
let destroyed = false

function current(operation: number, session: number): boolean {
  return !destroyed && operation === lifecycle && session === getSessionGeneration()
}

async function load(): Promise<void> {
  controller?.abort()
  const operation = lifecycle
  const requestId = ++loadRequest
  const session = getSessionGeneration()
  const request = new AbortController()
  controller = request
  loading.value = true
  error.value = ''
  try {
    const [questions, topicList] = await Promise.all([
      questionsApi.list({
        search: search.value.trim(),
        topicId: topicId.value,
        signal: request.signal,
      }),
      topicsApi.list('', request.signal),
    ])
    if (!current(operation, session) || requestId !== loadRequest) return
    items.value = questions
    topics.value = topicList
    loaded.value = true
  } catch (cause) {
    if (cause instanceof ApiAbortError || !current(operation, session) || requestId !== loadRequest)
      return
    error.value = cause instanceof ApiError ? cause.message : 'Не удалось загрузить вопросы.'
  } finally {
    if (current(operation, session) && requestId === loadRequest) loading.value = false
  }
}

async function remove(question: QuestionListResponse): Promise<void> {
  if (deletingId.value !== null) return
  if (!confirm(`Удалить вопрос «${question.text}»?`)) return
  const operation = lifecycle
  const deletionId = ++deletionRequest
  const session = getSessionGeneration()
  deletingId.value = question.id
  error.value = ''
  success.value = ''
  try {
    await questionsApi.remove(question.id)
    if (!current(operation, session) || deletionId !== deletionRequest) return
    items.value = items.value.filter((item) => item.id !== question.id)
    success.value = 'Вопрос удалён.'
    await load()
  } catch (cause) {
    if (!current(operation, session) || deletionId !== deletionRequest) return
    error.value = isUncertainMutationError(cause)
      ? 'Результат удаления неизвестен. Обновите список и проверьте наличие вопроса.'
      : cause instanceof ApiError && cause.status === 409
        ? 'Вопрос используется в билете или экзамене и не может быть удалён.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось удалить вопрос.'
  } finally {
    if (current(operation, session) && deletionId === deletionRequest) deletingId.value = null
  }
}

watch(
  () => route.query.topicId,
  (value) => {
    controller?.abort()
    lifecycle += 1
    loadRequest += 1
    deletionRequest += 1
    deletingId.value = null
    topicId.value = parsePositiveInt(value)
    void load()
  },
  { immediate: true },
)
onBeforeUnmount(() => {
  destroyed = true
  lifecycle += 1
  loadRequest += 1
  deletionRequest += 1
  controller?.abort()
})
</script>

<template>
  <section class="space-y-5">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <p class="text-sm font-semibold uppercase tracking-wider text-brand">Учебные материалы</p>
        <h1 class="mt-1 text-3xl font-bold">Вопросы</h1>
      </div>
      <RouterLink class="app-button" :to="{ name: 'admin-question-new' }"
        >Создать вопрос</RouterLink
      >
    </div>
    <AppAlert v-if="success" variant="success">{{ success }}</AppAlert>
    <AppAlert v-if="error && loaded">{{ error }}</AppAlert>
    <form class="grid gap-3 md:grid-cols-[1fr_240px_auto]" @submit.prevent="load">
      <input
        v-model="search"
        maxlength="200"
        class="app-input"
        aria-label="Поиск вопросов"
        placeholder="Поиск"
        :disabled="loading"
      />
      <select v-model="topicId" class="app-input" aria-label="Фильтр по теме" :disabled="loading">
        <option :value="undefined">Все темы</option>
        <option v-for="topic in topics" :key="topic.id" :value="topic.id">{{ topic.name }}</option>
      </select>
      <AppButton type="submit" variant="secondary" :disabled="loading">Найти</AppButton>
    </form>
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error && !loaded" :message="error" :retry="load" />
    <EmptyState v-else-if="!items.length" title="Вопросы не найдены" />
    <div v-else class="space-y-3">
      <article
        v-for="question in items"
        :key="question.id"
        class="rounded-app border border-line bg-surface p-4"
      >
        <div class="flex flex-wrap justify-between gap-3">
          <div>
            <h2 class="font-semibold">{{ question.text }}</h2>
            <p class="mt-1 text-sm text-muted">
              {{ question.topicName }} · вариантов: {{ question.answerOptionCount }} · создан
              {{ new Date(question.createdAt).toLocaleDateString('ru-RU') }}
            </p>
          </div>
          <div class="flex flex-wrap gap-2">
            <RouterLink
              class="app-button-secondary"
              :to="{ name: 'admin-question-edit', params: { id: question.id } }"
              >Изменить</RouterLink
            >
            <button
              type="button"
              class="app-button-danger"
              :disabled="deletingId !== null"
              @click="remove(question)"
            >
              {{ deletingId === question.id ? 'Удаление…' : 'Удалить' }}
            </button>
          </div>
        </div>
      </article>
    </div>
  </section>
</template>
