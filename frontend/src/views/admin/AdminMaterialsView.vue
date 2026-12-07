<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { examsApi, questionsApi, ticketsApi, topicsApi } from '@/api/admin'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import AppAlert from '@/components/AppAlert.vue'
import AppButton from '@/components/AppButton.vue'
import EmptyState from '@/components/EmptyState.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import QuestionPicker from '@/components/admin/QuestionPicker.vue'
import type {
  ExamListResponse,
  QuestionListResponse,
  TicketListResponse,
  TopicResponse,
} from '@/types/admin'
import { isUncertainMutationError } from '@/utils/attempts'
import { parsePositiveInt } from '@/utils/routeQuery'

type Material = 'tickets' | 'exams'
type PageMode = 'list' | 'create' | 'edit'
type ListItem = TicketListResponse | ExamListResponse

const route = useRoute()
const router = useRouter()
const material = computed<Material>(() =>
  route.meta.adminEntity === 'exams' ? 'exams' : 'tickets',
)
const mode = computed<PageMode>(() => {
  if (route.meta.pageMode === 'create') return 'create'
  if (route.meta.pageMode === 'edit') return 'edit'
  return 'list'
})
const isExam = computed(() => material.value === 'exams')
const id = computed(() => (mode.value === 'edit' ? parsePositiveInt(route.params.id) : undefined))
const limit = computed(() => (isExam.value ? 10 : null))
const listTitle = computed(() => (isExam.value ? 'Экзамены' : 'Тренировочные билеты'))
const title = ref('')
const description = ref('')
const items = ref<ListItem[]>([])
const questions = ref<QuestionListResponse[]>([])
const topics = ref<TopicResponse[]>([])
const selected = ref<number[]>([])
const search = ref('')
const topicId = ref<number | undefined>()
const loading = ref(false)
const loaded = ref(false)
const saving = ref(false)
const deletingId = ref<number | null>(null)
const error = ref('')
const success = ref('')
let controller: AbortController | null = null
let lifecycle = 0
let loadRequest = 0
let destroyed = false

function current(operation: number, session: number): boolean {
  return !destroyed && operation === lifecycle && session === getSessionGeneration()
}

function reset(): void {
  controller?.abort()
  lifecycle += 1
  loadRequest += 1
  title.value = ''
  description.value = ''
  items.value = []
  questions.value = []
  topics.value = []
  selected.value = []
  search.value = ''
  topicId.value = undefined
  loading.value = false
  loaded.value = false
  saving.value = false
  deletingId.value = null
  error.value = ''
  success.value = ''
}

async function load(): Promise<void> {
  controller?.abort()
  const operation = lifecycle
  const requestId = ++loadRequest
  const session = getSessionGeneration()
  const currentMaterial = material.value
  const currentMode = mode.value
  const currentId = id.value
  if (currentMode === 'edit' && currentId === undefined) {
    loading.value = false
    loaded.value = false
    error.value = 'Некорректный идентификатор материала.'
    return
  }
  const request = new AbortController()
  controller = request
  loading.value = true
  loaded.value = false
  error.value = ''
  try {
    if (currentMode === 'list') {
      if (currentMaterial === 'exams') {
        const examList = await examsApi.list(search.value.trim(), request.signal)
        if (!current(operation, session) || requestId !== loadRequest) return
        items.value = examList
      } else {
        const [ticketList, topicList] = await Promise.all([
          ticketsApi.list({
            search: search.value.trim(),
            topicId: topicId.value,
            signal: request.signal,
          }),
          topicsApi.list('', request.signal),
        ])
        if (!current(operation, session) || requestId !== loadRequest) return
        items.value = ticketList
        topics.value = topicList
      }
    } else {
      const [questionList, response] = await Promise.all([
        questionsApi.list({ signal: request.signal }),
        currentMode === 'edit'
          ? currentMaterial === 'exams'
            ? examsApi.get(currentId as number, request.signal)
            : ticketsApi.get(currentId as number, request.signal)
          : Promise.resolve(null),
      ])
      if (!current(operation, session) || requestId !== loadRequest) return
      questions.value = questionList
      if (response) {
        title.value = response.title
        description.value = response.description ?? ''
        selected.value = response.questions
          .slice()
          .sort((a, b) => a.position - b.position)
          .map((question) => question.id)
      }
    }
    if (current(operation, session) && requestId === loadRequest) loaded.value = true
  } catch (cause) {
    if (cause instanceof ApiAbortError || !current(operation, session) || requestId !== loadRequest)
      return
    error.value =
      cause instanceof ApiError && cause.status === 404
        ? 'Материал не найден.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось загрузить материалы.'
  } finally {
    if (current(operation, session) && requestId === loadRequest) loading.value = false
  }
}

async function save(): Promise<void> {
  if (
    saving.value ||
    deletingId.value !== null ||
    loading.value ||
    !loaded.value ||
    mode.value === 'list'
  )
    return
  const currentMaterial = material.value
  const currentMode = mode.value
  const currentId = id.value
  if (currentMode === 'edit' && currentId === undefined) return
  const uniqueIds = [...new Set(selected.value)]
  if (
    uniqueIds.length !== selected.value.length ||
    uniqueIds.some((value) => !Number.isInteger(value) || value <= 0)
  ) {
    error.value = 'Список вопросов содержит некорректные или повторяющиеся идентификаторы.'
    return
  }
  if (!title.value.trim()) {
    error.value = 'Укажите название материала.'
    return
  }
  if (currentMaterial === 'exams' ? uniqueIds.length !== 10 : uniqueIds.length < 1) {
    error.value =
      currentMaterial === 'exams'
        ? 'Экзамен должен содержать ровно 10 вопросов.'
        : 'Билет должен содержать минимум один вопрос.'
    return
  }
  const body = Object.freeze({
    title: title.value.trim(),
    description: description.value.trim() || null,
    questionIds: [...uniqueIds],
  })
  const operation = lifecycle
  const session = getSessionGeneration()
  saving.value = true
  error.value = ''
  try {
    if (currentMaterial === 'exams') {
      if (currentMode === 'edit') await examsApi.update(currentId as number, body)
      else await examsApi.create(body)
    } else if (currentMode === 'edit') await ticketsApi.update(currentId as number, body)
    else await ticketsApi.create(body)
    if (!current(operation, session)) return
    await router.push({ name: currentMaterial === 'exams' ? 'admin-exams' : 'admin-tickets' })
  } catch (cause) {
    if (!current(operation, session)) return
    error.value = isUncertainMutationError(cause)
      ? 'Результат сохранения неизвестен. Откройте список и получите актуальное состояние материала перед повтором.'
      : cause instanceof ApiError
        ? cause.message
        : 'Не удалось сохранить материал.'
  } finally {
    if (current(operation, session)) saving.value = false
  }
}

async function remove(item: ListItem): Promise<void> {
  if (deletingId.value !== null || saving.value) return
  const currentMaterial = material.value
  if (!confirm(`Удалить ${currentMaterial === 'exams' ? 'экзамен' : 'билет'} «${item.title}»?`))
    return
  const operation = lifecycle
  const session = getSessionGeneration()
  deletingId.value = item.id
  error.value = ''
  success.value = ''
  try {
    if (currentMaterial === 'exams') await examsApi.remove(item.id)
    else await ticketsApi.remove(item.id)
    if (!current(operation, session)) return
    success.value = 'Материал удалён.'
    await load()
  } catch (cause) {
    if (!current(operation, session)) return
    error.value = isUncertainMutationError(cause)
      ? 'Результат удаления неизвестен. Обновите список и проверьте наличие материала.'
      : cause instanceof ApiError && cause.status === 409
        ? 'Материал связан с сохранёнными данными и не может быть удалён.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось удалить материал.'
  } finally {
    if (current(operation, session)) deletingId.value = null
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
  <section class="space-y-5">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <p class="page-eyebrow">Учебные материалы</p>
        <h1 class="page-title">
          {{
            mode === 'list'
              ? listTitle
              : mode === 'create'
                ? `Создание ${isExam ? 'экзамена' : 'билета'}`
                : `Редактирование ${isExam ? 'экзамена' : 'билета'}`
          }}
        </h1>
      </div>
      <RouterLink
        v-if="mode === 'list'"
        class="app-button"
        :to="{ name: isExam ? 'admin-exam-new' : 'admin-ticket-new' }"
        >Создать</RouterLink
      >
    </div>
    <AppAlert v-if="success" variant="success">{{ success }}</AppAlert>
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error && !loaded" :message="error" :retry="load" />
    <template v-else>
      <AppAlert v-if="error">{{ error }}</AppAlert>
      <form v-if="mode !== 'list'" class="space-y-4" @submit.prevent="save">
        <label class="block text-sm font-semibold"
          >Название
          <input
            v-model="title"
            maxlength="300"
            class="app-input mt-1"
            :disabled="saving || !loaded"
            required
          />
        </label>
        <label class="block text-sm font-semibold"
          >Описание
          <textarea
            v-model="description"
            maxlength="4000"
            rows="3"
            class="app-input mt-1"
            :disabled="saving || !loaded"
          />
        </label>
        <QuestionPicker
          v-model="selected"
          :questions="questions"
          :max="limit"
          :disabled="saving || !loaded"
        />
        <p class="text-sm text-muted">
          {{
            isExam
              ? 'Экзамен: ровно 10 вопросов, 20 минут, не более 2 ошибок.'
              : 'Билет: минимум один вопрос.'
          }}
        </p>
        <div class="flex gap-3">
          <AppButton type="submit" :loading="saving" :disabled="!loaded">Сохранить</AppButton>
          <RouterLink
            class="app-button-secondary"
            :to="{ name: isExam ? 'admin-exams' : 'admin-tickets' }"
            >Отмена</RouterLink
          >
        </div>
      </form>
      <template v-else>
        <form
          class="grid gap-3"
          :class="isExam ? 'md:grid-cols-[1fr_auto]' : 'md:grid-cols-[1fr_240px_auto]'"
          @submit.prevent="load"
        >
          <input
            v-model="search"
            maxlength="200"
            class="app-input"
            :aria-label="isExam ? 'Поиск экзаменов' : 'Поиск билетов'"
            placeholder="Поиск"
            :disabled="loading"
          />
          <select
            v-if="!isExam"
            v-model="topicId"
            class="app-input"
            aria-label="Фильтр билетов по теме"
            :disabled="loading"
          >
            <option :value="undefined">Все темы</option>
            <option v-for="topic in topics" :key="topic.id" :value="topic.id">
              {{ topic.name }}
            </option>
          </select>
          <AppButton type="submit" variant="secondary" :disabled="loading">Найти</AppButton>
        </form>
        <EmptyState v-if="!items.length" title="Материалы не найдены" />
        <div v-else class="space-y-3">
          <article
            v-for="item in items"
            :key="item.id"
            class="rounded-app border border-line bg-surface p-4"
          >
            <div class="flex flex-wrap justify-between gap-3">
              <div class="min-w-0 flex-1">
                <h2 class="break-words font-semibold">{{ item.title }}</h2>
                <p class="mt-1 break-words text-sm leading-6 text-muted">
                  {{ item.description || 'Без описания' }} · вопросов: {{ item.questionCount }} ·
                  создан {{ new Date(item.createdAt).toLocaleDateString('ru-RU') }}
                </p>
              </div>
              <div class="flex flex-wrap gap-2">
                <RouterLink
                  class="app-button-secondary"
                  :to="{
                    name: isExam ? 'admin-exam-edit' : 'admin-ticket-edit',
                    params: { id: item.id },
                  }"
                  >Изменить</RouterLink
                >
                <button
                  type="button"
                  class="app-button-danger"
                  :disabled="deletingId !== null"
                  @click="remove(item)"
                >
                  {{ deletingId === item.id ? 'Удаление…' : 'Удалить' }}
                </button>
              </div>
            </div>
          </article>
        </div>
      </template>
    </template>
  </section>
</template>
