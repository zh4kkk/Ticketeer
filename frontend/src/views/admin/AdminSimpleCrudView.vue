<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { groupsApi, topicsApi } from '@/api/admin'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import AppAlert from '@/components/AppAlert.vue'
import AppButton from '@/components/AppButton.vue'
import EmptyState from '@/components/EmptyState.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { GroupResponse, TopicResponse } from '@/types/admin'
import { isUncertainMutationError } from '@/utils/attempts'
import { parsePositiveInt } from '@/utils/routeQuery'

type Entity = 'groups' | 'topics'
type PageMode = 'list' | 'create' | 'edit'
type Item = GroupResponse | TopicResponse

const route = useRoute()
const router = useRouter()
const entity = computed<Entity>(() => (route.meta.adminEntity === 'topics' ? 'topics' : 'groups'))
const mode = computed<PageMode>(() => {
  if (route.meta.pageMode === 'create') return 'create'
  if (route.meta.pageMode === 'edit') return 'edit'
  return 'list'
})
const id = computed(() => (mode.value === 'edit' ? parsePositiveInt(route.params.id) : undefined))
const isTopic = computed(() => entity.value === 'topics')
const sectionTitle = computed(() => (isTopic.value ? 'Темы' : 'Группы'))
const itemTitle = computed(() => (isTopic.value ? 'темы' : 'группы'))
const list = ref<Item[]>([])
const loading = ref(false)
const loaded = ref(false)
const saving = ref(false)
const deletingId = ref<number | null>(null)
const error = ref('')
const success = ref('')
const search = ref('')
const name = ref('')
const description = ref('')
let controller: AbortController | null = null
let lifecycle = 0
let loadRequest = 0
let destroyed = false

function current(operation: number, session: number): boolean {
  return !destroyed && operation === lifecycle && session === getSessionGeneration()
}

function resetState(): void {
  controller?.abort()
  lifecycle += 1
  loadRequest += 1
  list.value = []
  loaded.value = false
  loading.value = false
  saving.value = false
  deletingId.value = null
  error.value = ''
  success.value = ''
  search.value = ''
  name.value = ''
  description.value = ''
}

async function load(): Promise<void> {
  controller?.abort()
  const operation = lifecycle
  const requestId = ++loadRequest
  const session = getSessionGeneration()
  const currentEntity = entity.value
  const currentMode = mode.value
  const currentId = id.value
  const request = new AbortController()
  controller = request
  loaded.value = false
  loading.value = true
  error.value = ''
  if (currentMode === 'edit' && currentId === undefined) {
    error.value = 'Некорректный идентификатор записи.'
    loading.value = false
    return
  }
  if (currentMode === 'create') {
    loaded.value = true
    loading.value = false
    return
  }
  try {
    if (currentMode === 'list') {
      const response =
        currentEntity === 'topics'
          ? await topicsApi.list(search.value.trim(), request.signal)
          : await groupsApi.list(request.signal)
      if (!current(operation, session) || requestId !== loadRequest) return
      list.value = response
    } else {
      const value =
        currentEntity === 'topics'
          ? await topicsApi.get(currentId as number, request.signal)
          : await groupsApi.get(currentId as number, request.signal)
      if (!current(operation, session) || requestId !== loadRequest) return
      name.value = value.name
      description.value = value.description ?? ''
    }
    if (current(operation, session) && requestId === loadRequest) loaded.value = true
  } catch (cause) {
    if (cause instanceof ApiAbortError || !current(operation, session) || requestId !== loadRequest)
      return
    error.value =
      cause instanceof ApiError && cause.status === 404
        ? 'Запись не найдена.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось загрузить данные.'
  } finally {
    if (current(operation, session) && requestId === loadRequest) loading.value = false
  }
}

async function save(): Promise<void> {
  if (saving.value || deletingId.value !== null || !loaded.value || loading.value) return
  const currentEntity = entity.value
  const currentMode = mode.value
  const currentId = id.value
  if (currentMode === 'list' || (currentMode === 'edit' && currentId === undefined)) return
  const body = Object.freeze({
    name: name.value.trim(),
    description: description.value.trim() || null,
  })
  if (!body.name) {
    error.value = 'Название обязательно.'
    return
  }
  const operation = lifecycle
  const session = getSessionGeneration()
  saving.value = true
  error.value = ''
  try {
    if (currentEntity === 'topics') {
      if (currentMode === 'edit') await topicsApi.update(currentId as number, body)
      else await topicsApi.create(body)
    } else if (currentMode === 'edit') await groupsApi.update(currentId as number, body)
    else await groupsApi.create(body)
    if (!current(operation, session)) return
    await router.push({ name: currentEntity === 'topics' ? 'admin-topics' : 'admin-groups' })
  } catch (cause) {
    if (!current(operation, session)) return
    error.value = isUncertainMutationError(cause)
      ? 'Результат сохранения неизвестен. Не повторяйте запрос автоматически: откройте список и проверьте запись.'
      : cause instanceof ApiError
        ? cause.message
        : 'Не удалось сохранить запись.'
  } finally {
    if (current(operation, session)) saving.value = false
  }
}

async function remove(item: Item): Promise<void> {
  if (deletingId.value !== null || saving.value) return
  const currentEntity = entity.value
  if (!confirm(`Удалить ${currentEntity === 'topics' ? 'тему' : 'группу'} «${item.name}»?`)) return
  const operation = lifecycle
  const session = getSessionGeneration()
  deletingId.value = item.id
  error.value = ''
  success.value = ''
  try {
    if (currentEntity === 'topics') await topicsApi.remove(item.id)
    else await groupsApi.remove(item.id)
    if (!current(operation, session)) return
    success.value = 'Запись удалена.'
    await load()
  } catch (cause) {
    if (!current(operation, session)) return
    error.value = isUncertainMutationError(cause)
      ? 'Результат удаления неизвестен. Обновите список и проверьте наличие записи.'
      : cause instanceof ApiError && cause.status === 409
        ? 'Запись используется другими данными и не может быть удалена.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось удалить запись.'
  } finally {
    if (current(operation, session)) deletingId.value = null
  }
}

function applySearch(): void {
  if (mode.value === 'list') void load()
}

watch(
  () => `${String(route.name)}:${String(route.params.id ?? '')}`,
  () => {
    resetState()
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
        <p class="text-sm font-semibold uppercase tracking-wider text-brand">Администрирование</p>
        <h1 class="mt-1 text-3xl font-bold">
          {{
            mode === 'list'
              ? sectionTitle
              : mode === 'create'
                ? `Создание ${itemTitle}`
                : `Редактирование ${itemTitle}`
          }}
        </h1>
      </div>
      <RouterLink
        v-if="mode === 'list'"
        :to="{ name: isTopic ? 'admin-topic-new' : 'admin-group-new' }"
        class="app-button"
        >Создать</RouterLink
      >
    </div>
    <AppAlert v-if="success" variant="success">{{ success }}</AppAlert>
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error && !loaded" :message="error" :retry="load" />
    <template v-else>
      <AppAlert v-if="error">{{ error }}</AppAlert>
      <form
        v-if="mode !== 'list'"
        class="max-w-2xl space-y-4 rounded-app border border-line bg-surface p-5"
        @submit.prevent="save"
      >
        <label class="block text-sm font-semibold"
          >Название
          <input
            v-model="name"
            maxlength="200"
            class="app-input mt-1"
            :disabled="saving || !loaded"
            required
          />
        </label>
        <label class="block text-sm font-semibold"
          >Описание
          <textarea
            v-model="description"
            maxlength="2000"
            rows="5"
            class="app-input mt-1"
            :disabled="saving || !loaded"
          />
        </label>
        <div class="flex gap-3">
          <AppButton type="submit" :loading="saving" :disabled="!loaded">Сохранить</AppButton>
          <RouterLink
            class="app-button-secondary"
            :to="{ name: isTopic ? 'admin-topics' : 'admin-groups' }"
            >Отмена</RouterLink
          >
        </div>
      </form>
      <template v-else>
        <form v-if="isTopic" class="flex gap-3" @submit.prevent="applySearch">
          <input
            v-model="search"
            maxlength="200"
            class="app-input max-w-md"
            aria-label="Поиск тем"
            placeholder="Поиск тем"
            :disabled="loading"
          />
          <AppButton type="submit" variant="secondary" :disabled="loading">Найти</AppButton>
        </form>
        <div v-else class="flex gap-3">
          <AppButton variant="secondary" @click="load">Обновить</AppButton>
        </div>
        <EmptyState v-if="!list.length" title="Записей нет" />
        <div v-else class="grid gap-3 md:grid-cols-2">
          <article
            v-for="item in list"
            :key="item.id"
            class="rounded-app border border-line bg-surface p-4"
          >
            <h2 class="font-semibold">{{ item.name }}</h2>
            <p class="mt-2 text-sm text-muted">{{ item.description || 'Описание не задано.' }}</p>
            <div class="mt-4 flex flex-wrap gap-2">
              <RouterLink
                class="app-button-secondary"
                :to="{
                  name: isTopic ? 'admin-topic-edit' : 'admin-group-edit',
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
              <RouterLink
                v-if="isTopic"
                class="app-button-secondary"
                :to="{ name: 'admin-questions', query: { topicId: item.id } }"
                >Вопросы</RouterLink
              >
            </div>
          </article>
        </div>
      </template>
    </template>
  </section>
</template>
