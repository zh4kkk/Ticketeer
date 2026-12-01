<script setup lang="ts">
import { computed, onBeforeUnmount, ref } from 'vue'
import { usersApi, groupsApi } from '@/api/admin'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import type { UserResponse, GroupResponse } from '@/types/admin'
import LoadingState from '@/components/LoadingState.vue'
import EmptyState from '@/components/EmptyState.vue'
import AppAlert from '@/components/AppAlert.vue'
import ErrorState from '@/components/ErrorState.vue'
const users = ref<UserResponse[]>([])
const groups = ref<GroupResponse[]>([])
const loading = ref(true)
const loaded = ref(false)
const error = ref('')
const search = ref('')
const groupId = ref<number | 'all'>('all')
const active = ref('all')
let controller: AbortController | null = null
let requestId = 0
let destroyed = false
const filtered = computed(() =>
  users.value.filter(
    (u) =>
      (!search.value ||
        `${u.fullName} ${u.login} ${u.groupName || ''}`
          .toLowerCase()
          .includes(search.value.toLowerCase())) &&
      (groupId.value === 'all' || u.groupId === groupId.value) &&
      (active.value === 'all' || String(u.isActive) === active.value),
  ),
)
async function load() {
  controller?.abort()
  const operation = ++requestId
  const session = getSessionGeneration()
  const request = new AbortController()
  controller = request
  loading.value = true
  error.value = ''
  try {
    const [userList, groupList] = await Promise.all([
      usersApi.list(request.signal),
      groupsApi.list(request.signal),
    ])
    if (destroyed || operation !== requestId || session !== getSessionGeneration()) return
    users.value = userList
    groups.value = groupList
    loaded.value = true
  } catch (cause) {
    if (
      cause instanceof ApiAbortError ||
      destroyed ||
      operation !== requestId ||
      session !== getSessionGeneration()
    )
      return
    error.value = cause instanceof ApiError ? cause.message : 'Не удалось загрузить пользователей.'
  } finally {
    if (!destroyed && operation === requestId && session === getSessionGeneration())
      loading.value = false
  }
}
void load()
onBeforeUnmount(() => {
  destroyed = true
  requestId += 1
  controller?.abort()
})
</script>
<template>
  <section class="space-y-5">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <p class="text-sm font-semibold uppercase tracking-wider text-brand">Администрирование</p>
        <h1 class="mt-1 text-3xl font-bold">Пользователи</h1>
      </div>
      <RouterLink class="app-button" :to="{ name: 'admin-user-new' }">Создать кассира</RouterLink>
    </div>
    <AppAlert v-if="error && loaded">{{ error }}</AppAlert>
    <div class="grid gap-3 sm:grid-cols-3">
      <input
        v-model="search"
        class="app-input"
        aria-label="Поиск кассиров"
        placeholder="Поиск по ФИО, логину, группе"
      /><select v-model="groupId" class="app-input" aria-label="Фильтр кассиров по группе">
        <option value="all">Все группы</option>
        <option v-for="group in groups" :key="group.id" :value="group.id">
          {{ group.name }}
        </option></select
      ><select v-model="active" class="app-input" aria-label="Фильтр по статусу учётной записи">
        <option value="all">Любая активность</option>
        <option value="true">Активные</option>
        <option value="false">Деактивированные</option>
      </select>
    </div>
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error && !loaded" :message="error" :retry="load" />
    <EmptyState v-else-if="!filtered.length" title="Кассиры не найдены" />
    <div v-else class="overflow-x-auto rounded-app border border-line bg-surface">
      <table class="w-full text-left text-sm">
        <thead class="bg-canvas">
          <tr>
            <th class="p-3">ФИО</th>
            <th class="p-3">Логин</th>
            <th class="p-3">Группа</th>
            <th class="p-3">Статус</th>
            <th class="p-3">Создан</th>
            <th class="p-3"></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="u in filtered" :key="u.id" class="border-t border-line">
            <td class="p-3 font-medium">{{ u.fullName }}</td>
            <td class="p-3">{{ u.login }}</td>
            <td class="p-3">{{ u.groupName || '—' }}</td>
            <td class="p-3">{{ u.isActive ? 'Активна' : 'Деактивирована' }}</td>
            <td class="p-3">{{ new Date(u.createdAt).toLocaleDateString('ru-RU') }}</td>
            <td class="p-3">
              <RouterLink
                class="text-secondary underline"
                :to="{ name: 'admin-user-edit', params: { id: u.id } }"
                >Изменить</RouterLink
              >
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </section>
</template>
