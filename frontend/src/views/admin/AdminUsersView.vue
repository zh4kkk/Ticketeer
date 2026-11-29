<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { usersApi, groupsApi } from '@/api/admin'
import { ApiError } from '@/api/http'
import type { UserResponse, GroupResponse } from '@/types/admin'
import LoadingState from '@/components/LoadingState.vue'
import EmptyState from '@/components/EmptyState.vue'
import AppAlert from '@/components/AppAlert.vue'
const users = ref<UserResponse[]>([]),
  groups = ref<GroupResponse[]>([]),
  loading = ref(true),
  error = ref(''),
  search = ref(''),
  role = ref('all'),
  active = ref('all')
const filtered = computed(() =>
  users.value.filter(
    (u) =>
      (!search.value ||
        `${u.fullName} ${u.login} ${u.groupName || ''}`
          .toLowerCase()
          .includes(search.value.toLowerCase())) &&
      (role.value === 'all' || u.role === role.value) &&
      (active.value === 'all' || String(u.isActive) === active.value),
  ),
)
async function load() {
  loading.value = true
  error.value = ''
  try {
    ;[users.value, groups.value] = await Promise.all([usersApi.list(), groupsApi.list()])
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить пользователей.'
  } finally {
    loading.value = false
  }
}
onMounted(load)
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
    <AppAlert v-if="error" tone="danger">{{ error }}</AppAlert>
    <div class="grid gap-3 sm:grid-cols-3">
      <input v-model="search" class="app-input" placeholder="Поиск по ФИО, логину, группе" /><select
        v-model="role"
        class="app-input"
      >
        <option value="all">Все роли</option>
        <option value="Cashier">Кассиры</option>
        <option value="Admin">Администраторы</option></select
      ><select v-model="active" class="app-input">
        <option value="all">Любая активность</option>
        <option value="true">Активные</option>
        <option value="false">Деактивированные</option>
      </select>
    </div>
    <LoadingState v-if="loading" /><EmptyState
      v-else-if="!filtered.length"
      title="Пользователи не найдены"
    />
    <div v-else class="overflow-x-auto rounded-app border border-line bg-surface">
      <table class="w-full text-left text-sm">
        <thead class="bg-canvas">
          <tr>
            <th class="p-3">ФИО</th>
            <th class="p-3">Логин</th>
            <th class="p-3">Роль</th>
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
            <td class="p-3">{{ u.role === 'Cashier' ? 'Кассир' : 'Администратор' }}</td>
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
