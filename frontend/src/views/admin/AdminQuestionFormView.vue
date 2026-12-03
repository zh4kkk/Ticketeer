<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { questionsApi, topicsApi } from '@/api/admin'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import AppAlert from '@/components/AppAlert.vue'
import AppButton from '@/components/AppButton.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { TopicResponse } from '@/types/admin'
import { isUncertainMutationError } from '@/utils/attempts'
import { parsePositiveInt } from '@/utils/routeQuery'

interface LocalOption {
  key: number
  text: string
}

const route = useRoute()
const router = useRouter()
const editing = computed(() => route.name === 'admin-question-edit')
const id = computed(() => (editing.value ? parsePositiveInt(route.params.id) : undefined))
const topics = ref<TopicResponse[]>([])
const topicId = ref<number | undefined>()
const text = ref('')
const options = ref<LocalOption[]>([])
const correctOptionKey = ref<number | null>(null)
const loading = ref(false)
const loaded = ref(false)
const saving = ref(false)
const error = ref('')
let nextKey = 1
let controller: AbortController | null = null
let lifecycle = 0
let loadRequest = 0
let destroyed = false

function current(operation: number, session: number): boolean {
  return !destroyed && operation === lifecycle && session === getSessionGeneration()
}

function add(): void {
  if (saving.value) return
  options.value.push({ key: nextKey++, text: '' })
}

function remove(index: number): void {
  if (saving.value || index < 0 || index >= options.value.length) return
  const removed = options.value[index]
  options.value.splice(index, 1)
  if (removed?.key === correctOptionKey.value) correctOptionKey.value = null
}

function reset(): void {
  controller?.abort()
  lifecycle += 1
  loadRequest += 1
  topics.value = []
  topicId.value = undefined
  text.value = ''
  options.value = []
  correctOptionKey.value = null
  loading.value = false
  loaded.value = false
  saving.value = false
  error.value = ''
  nextKey = 1
}

async function load(): Promise<void> {
  controller?.abort()
  const operation = lifecycle
  const requestId = ++loadRequest
  const session = getSessionGeneration()
  const currentId = id.value
  if (editing.value && currentId === undefined) {
    error.value = 'Некорректный идентификатор вопроса.'
    return
  }
  const request = new AbortController()
  controller = request
  loading.value = true
  loaded.value = false
  error.value = ''
  try {
    const [topicList, question] = await Promise.all([
      topicsApi.list('', request.signal),
      editing.value ? questionsApi.get(currentId as number, request.signal) : Promise.resolve(null),
    ])
    if (!current(operation, session) || requestId !== loadRequest) return
    topics.value = topicList
    if (question) {
      topicId.value = question.topicId
      text.value = question.text
      options.value = question.answerOptions
        .slice()
        .sort((a, b) => a.position - b.position)
        .map((option) => ({ key: nextKey++, text: option.text }))
      const correctIndex = question.answerOptions
        .slice()
        .sort((a, b) => a.position - b.position)
        .findIndex((option) => option.isCorrect)
      correctOptionKey.value = correctIndex >= 0 ? (options.value[correctIndex]?.key ?? null) : null
    } else {
      add()
      add()
    }
    loaded.value = true
  } catch (cause) {
    if (cause instanceof ApiAbortError || !current(operation, session) || requestId !== loadRequest)
      return
    error.value =
      cause instanceof ApiError && cause.status === 404
        ? 'Вопрос не найден.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось загрузить форму вопроса.'
  } finally {
    if (current(operation, session) && requestId === loadRequest) loading.value = false
  }
}

async function save(): Promise<void> {
  if (saving.value || loading.value || !loaded.value) return
  const currentId = id.value
  if (editing.value && currentId === undefined) return
  if (!topicId.value || !text.value.trim()) {
    error.value = 'Укажите тему и текст вопроса.'
    return
  }
  if (options.value.length < 2) {
    error.value = 'Вопрос должен содержать минимум два варианта ответа.'
    return
  }
  if (options.value.some((option) => !option.text.trim())) {
    error.value = 'Заполните текст каждого варианта ответа.'
    return
  }
  const normalizedOptions = options.value.map((option) => option.text.trim().toLocaleLowerCase())
  if (new Set(normalizedOptions).size !== normalizedOptions.length) {
    error.value = 'Варианты ответа не должны повторяться.'
    return
  }
  if (
    correctOptionKey.value === null ||
    !options.value.some((o) => o.key === correctOptionKey.value)
  ) {
    error.value = 'Выберите ровно один правильный вариант.'
    return
  }
  const body = Object.freeze({
    topicId: topicId.value,
    text: text.value.trim(),
    answerOptions: options.value.map((option) => ({
      text: option.text.trim(),
      isCorrect: option.key === correctOptionKey.value,
    })),
  })
  const operation = lifecycle
  const session = getSessionGeneration()
  saving.value = true
  error.value = ''
  try {
    if (editing.value) await questionsApi.update(currentId as number, body)
    else await questionsApi.create(body)
    if (!current(operation, session)) return
    await router.push({ name: 'admin-questions' })
  } catch (cause) {
    if (!current(operation, session)) return
    error.value = isUncertainMutationError(cause)
      ? 'Результат сохранения неизвестен. Откройте список вопросов и проверьте данные перед повтором.'
      : cause instanceof ApiError
        ? cause.message
        : 'Не удалось сохранить вопрос.'
  } finally {
    if (current(operation, session)) saving.value = false
  }
}

watch(
  () => `${String(route.name)}:${String(route.params.id ?? '')}`,
  () => {
    reset()
    void load()
  },
  { immediate: true },
)
onBeforeUnmount(() => {
  destroyed = true
  lifecycle += 1
  loadRequest += 1
  controller?.abort()
})
</script>

<template>
  <section class="max-w-3xl space-y-5">
    <h1 class="text-3xl font-bold">{{ editing ? 'Редактирование вопроса' : 'Новый вопрос' }}</h1>
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error && !loaded" :message="error" :retry="load" />
    <template v-else-if="loaded">
      <AppAlert v-if="error">{{ error }}</AppAlert>
      <form class="space-y-4 rounded-app border border-line bg-surface p-5" @submit.prevent="save">
        <label class="block text-sm font-semibold"
          >Тема
          <select v-model="topicId" class="app-input mt-1" :disabled="saving" required>
            <option :value="undefined">Выберите тему</option>
            <option v-for="topic in topics" :key="topic.id" :value="topic.id">
              {{ topic.name }}
            </option>
          </select>
        </label>
        <label class="block text-sm font-semibold"
          >Текст вопроса
          <textarea
            v-model="text"
            maxlength="10000"
            rows="5"
            class="app-input mt-1"
            :disabled="saving"
            required
          />
        </label>
        <div>
          <div class="flex flex-wrap items-center justify-between gap-3">
            <h2 class="font-semibold">Варианты ответа</h2>
            <button type="button" class="app-button-secondary" :disabled="saving" @click="add">
              Добавить
            </button>
          </div>
          <div
            v-for="(option, index) in options"
            :key="option.key"
            class="mt-2 grid grid-cols-[auto_minmax(0,1fr)] items-center gap-2 sm:grid-cols-[auto_minmax(0,1fr)_auto]"
          >
            <input
              v-model="correctOptionKey"
              type="radio"
              name="correct-option"
              :value="option.key"
              :disabled="saving"
              :aria-label="`Правильный вариант ${index + 1}`"
            />
            <input
              v-model="option.text"
              maxlength="2000"
              class="app-input"
              :aria-label="`Текст варианта ${index + 1}`"
              :disabled="saving"
              :placeholder="`Вариант ${index + 1}`"
            />
            <button
              type="button"
              class="app-button-danger col-start-2 justify-self-start sm:col-start-3 sm:row-start-1"
              :disabled="saving"
              @click="remove(index)"
            >
              Удалить
            </button>
          </div>
        </div>
        <div class="flex flex-wrap gap-3">
          <AppButton type="submit" :loading="saving">Сохранить</AppButton>
          <RouterLink class="app-button-secondary" :to="{ name: 'admin-questions' }"
            >Отмена</RouterLink
          >
        </div>
      </form>
    </template>
  </section>
</template>
