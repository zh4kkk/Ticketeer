<script setup lang="ts">
import { onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { groupsApi } from '@/api/admin'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import { getAdminGroupStatistics, getAdminUserStatistics } from '@/api/statistics'
import AppAlert from '@/components/AppAlert.vue'
import CatalogPagination from '@/components/CatalogPagination.vue'
import EmptyState from '@/components/EmptyState.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { GroupResponse, GroupStatisticsResponse, UserStatisticsResponse } from '@/types/admin'
import type { PagedResponse } from '@/types/api'
import { parsePage, parsePositiveInt } from '@/utils/routeQuery'

const route = useRoute()
const router = useRouter()
const pageSize = 20
const users = ref<PagedResponse<UserStatisticsResponse> | null>(null)
const groups = ref<GroupStatisticsResponse[]>([])
const groupOptions = ref<GroupResponse[]>([])
const groupId = ref<number | undefined>()
const usersLoading = ref(false)
const groupsLoading = ref(false)
const optionsLoading = ref(false)
const usersError = ref('')
const groupsError = ref('')
const optionsError = ref('')
let usersController: AbortController | null = null
let groupsController: AbortController | null = null
let optionsController: AbortController | null = null
let usersRequest = 0
let groupsRequest = 0
let optionsRequest = 0
let destroyed = false

async function loadUsers(): Promise<void> {
  usersController?.abort()
  const operation = ++usersRequest
  const session = getSessionGeneration()
  const page = parsePage(route.query.page, pageSize)
  const filter = parsePositiveInt(route.query.groupId)
  groupId.value = filter
  const request = new AbortController()
  usersController = request
  usersLoading.value = true
  usersError.value = ''
  try {
    const response = await getAdminUserStatistics({
      page,
      pageSize,
      groupId: filter,
      signal: request.signal,
    })
    if (destroyed || operation !== usersRequest || session !== getSessionGeneration()) return
    users.value = response
    const lastPage = Math.max(1, Math.ceil(response.totalCount / pageSize))
    if (page > lastPage)
      await router.replace({
        name: 'admin-statistics',
        query: {
          ...(filter ? { groupId: String(filter) } : {}),
          ...(lastPage > 1 ? { page: String(lastPage) } : {}),
        },
      })
  } catch (cause) {
    if (
      cause instanceof ApiAbortError ||
      destroyed ||
      operation !== usersRequest ||
      session !== getSessionGeneration()
    )
      return
    users.value = null
    usersError.value =
      cause instanceof ApiError ? cause.message : 'Не удалось загрузить статистику сотрудников.'
  } finally {
    if (!destroyed && operation === usersRequest && session === getSessionGeneration())
      usersLoading.value = false
  }
}

async function loadGroups(): Promise<void> {
  groupsController?.abort()
  const operation = ++groupsRequest
  const session = getSessionGeneration()
  const request = new AbortController()
  groupsController = request
  groupsLoading.value = true
  groupsError.value = ''
  try {
    const response = await getAdminGroupStatistics(request.signal)
    if (destroyed || operation !== groupsRequest || session !== getSessionGeneration()) return
    groups.value = response
  } catch (cause) {
    if (
      cause instanceof ApiAbortError ||
      destroyed ||
      operation !== groupsRequest ||
      session !== getSessionGeneration()
    )
      return
    groupsError.value =
      cause instanceof ApiError ? cause.message : 'Не удалось загрузить статистику групп.'
  } finally {
    if (!destroyed && operation === groupsRequest && session === getSessionGeneration())
      groupsLoading.value = false
  }
}

async function loadGroupOptions(): Promise<void> {
  optionsController?.abort()
  const operation = ++optionsRequest
  const session = getSessionGeneration()
  const request = new AbortController()
  optionsController = request
  optionsLoading.value = true
  optionsError.value = ''
  try {
    const response = await groupsApi.list(request.signal)
    if (destroyed || operation !== optionsRequest || session !== getSessionGeneration()) return
    groupOptions.value = response
  } catch (cause) {
    if (
      cause instanceof ApiAbortError ||
      destroyed ||
      operation !== optionsRequest ||
      session !== getSessionGeneration()
    )
      return
    optionsError.value =
      cause instanceof ApiError ? cause.message : 'Не удалось загрузить список групп.'
  } finally {
    if (!destroyed && operation === optionsRequest && session === getSessionGeneration())
      optionsLoading.value = false
  }
}

function changeGroup(): void {
  void router.push({
    name: 'admin-statistics',
    query: groupId.value ? { groupId: String(groupId.value) } : {},
  })
}
function changePage(page: number): void {
  void router.push({
    name: 'admin-statistics',
    query: {
      ...(groupId.value ? { groupId: String(groupId.value) } : {}),
      ...(page > 1 ? { page: String(page) } : {}),
    },
  })
}
function percentage(value: number): string {
  return `${new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 2 }).format(value)}%`
}

watch(
  () => route.fullPath,
  () => void loadUsers(),
  { immediate: true },
)
void loadGroups()
void loadGroupOptions()
onBeforeUnmount(() => {
  destroyed = true
  usersRequest += 1
  groupsRequest += 1
  optionsRequest += 1
  usersController?.abort()
  groupsController?.abort()
  optionsController?.abort()
})
</script>

<template>
  <section class="space-y-6">
    <h1 class="text-3xl font-bold">Статистика</h1>
    <section class="rounded-app border border-line bg-surface p-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <h2 class="text-xl font-semibold">Сотрудники</h2>
        <select
          v-model="groupId"
          class="app-input max-w-xs"
          aria-label="Фильтр статистики сотрудников по группе"
          :disabled="usersLoading || optionsLoading"
          @change="changeGroup"
        >
          <option :value="undefined">Все группы</option>
          <option v-for="group in groupOptions" :key="group.id" :value="group.id">
            {{ group.name }}
          </option>
        </select>
      </div>
      <AppAlert v-if="optionsError" class="mt-3">{{ optionsError }}</AppAlert>
      <LoadingState v-if="usersLoading" />
      <ErrorState v-else-if="usersError" :message="usersError" :retry="loadUsers" />
      <EmptyState
        v-else-if="!users || !users.items.length"
        class="mt-4"
        title="Сотрудники не найдены"
      />
      <div v-else class="mt-4 overflow-x-auto">
        <table class="w-full text-left text-sm">
          <thead>
            <tr>
              <th class="p-2">Сотрудник</th>
              <th class="p-2">Группа</th>
              <th class="p-2">Статус</th>
              <th class="p-2">Тренировки</th>
              <th class="p-2">Экзамены</th>
              <th class="p-2">Сдано</th>
              <th class="p-2">Правильные ответы</th>
              <th class="p-2">Успешность экзаменов</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="user in users.items" :key="user.userId" class="border-t border-line">
              <td class="p-2">
                <RouterLink
                  class="text-secondary underline"
                  :to="{ name: 'admin-user-statistics', params: { id: user.userId } }"
                  >{{ user.fullName }}</RouterLink
                >
              </td>
              <td class="p-2">{{ user.groupName || '—' }}</td>
              <td class="p-2">{{ user.isActive ? 'Активен' : 'Деактивирован' }}</td>
              <td class="p-2">{{ user.statistics.completedTrainingCount }}</td>
              <td class="p-2">{{ user.statistics.finishedExamCount }}</td>
              <td class="p-2">{{ user.statistics.passedExamCount }}</td>
              <td class="p-2">{{ percentage(user.statistics.correctAnswerPercentage) }}</td>
              <td class="p-2">{{ percentage(user.statistics.examPassPercentage) }}</td>
            </tr>
          </tbody>
        </table>
        <CatalogPagination
          :page="users.page"
          :page-size="users.pageSize"
          :total-count="users.totalCount"
          :disabled="usersLoading"
          @change="changePage"
        />
      </div>
    </section>
    <section class="rounded-app border border-line bg-surface p-4">
      <h2 class="text-xl font-semibold">Группы</h2>
      <LoadingState v-if="groupsLoading" />
      <ErrorState v-else-if="groupsError" :message="groupsError" :retry="loadGroups" />
      <EmptyState v-else-if="!groups.length" class="mt-3" title="Групп нет" />
      <div v-else class="mt-3 grid gap-3 md:grid-cols-2">
        <article v-for="group in groups" :key="group.id" class="rounded-app border border-line p-3">
          <h3 class="font-semibold">{{ group.name }}</h3>
          <p class="mt-1 text-sm text-muted">
            Сотрудников: {{ group.currentEmployeeCount }} (активных
            {{ group.currentActiveEmployeeCount }})
          </p>
          <p class="text-sm">
            Тренировок: {{ group.completedTrainingCount }} · экзаменов:
            {{ group.finishedExamCount }} · сдано: {{ group.passedExamCount }}
          </p>
          <RouterLink
            class="text-sm text-secondary underline"
            :to="{ name: 'admin-group-statistics', params: { id: group.id } }"
            >Подробнее</RouterLink
          >
        </article>
      </div>
    </section>
  </section>
</template>
