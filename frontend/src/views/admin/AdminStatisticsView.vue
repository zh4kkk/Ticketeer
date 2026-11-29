<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { getAdminGroupStatistics, getAdminUserStatistics } from '@/api/statistics'
import { groupsApi } from '@/api/admin'
import { ApiError } from '@/api/http'
import type { GroupResponse } from '@/types/admin'
import type { GroupStatisticsResponse, UserStatisticsResponse } from '@/types/admin'
import LoadingState from '@/components/LoadingState.vue'
import AppAlert from '@/components/AppAlert.vue'
const users = ref<UserStatisticsResponse[]>([]),
  groups = ref<GroupStatisticsResponse[]>([]),
  groupOptions = ref<GroupResponse[]>([]),
  groupId = ref<number | undefined>(),
  loading = ref(true),
  error = ref('')
async function load() {
  loading.value = true
  try {
    const [u, g, opts] = await Promise.all([
      getAdminUserStatistics({ groupId: groupId.value }),
      getAdminGroupStatistics(),
      groupsApi.list(),
    ])
    users.value = u.items
    groups.value = g
    groupOptions.value = opts
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить статистику.'
  } finally {
    loading.value = false
  }
}
onMounted(load)
</script>
<template>
  <section class="space-y-6">
    <h1 class="text-3xl font-bold">Статистика</h1>
    <AppAlert v-if="error" tone="danger">{{ error }}</AppAlert>
    <div class="rounded-app border border-line bg-surface p-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <h2 class="text-xl font-semibold">Сотрудники</h2>
        <select v-model="groupId" class="app-input max-w-xs" @change="load">
          <option :value="undefined">Все группы</option>
          <option v-for="g in groupOptions" :key="g.id" :value="g.id">{{ g.name }}</option>
        </select>
      </div>
      <LoadingState v-if="loading" />
      <div v-else class="mt-4 overflow-x-auto">
        <table class="w-full text-left text-sm">
          <thead>
            <tr>
              <th class="p-2">Сотрудник</th>
              <th class="p-2">Группа</th>
              <th class="p-2">Тренировки</th>
              <th class="p-2">Экзамены</th>
              <th class="p-2">Сдача</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="u in users" :key="u.userId" class="border-t border-line">
              <td class="p-2">
                <RouterLink
                  class="text-secondary underline"
                  :to="{ name: 'admin-user-statistics', params: { id: u.userId } }"
                  >{{ u.fullName }}</RouterLink
                >
              </td>
              <td class="p-2">{{ u.groupName || '—' }}</td>
              <td class="p-2">{{ u.statistics.completedTrainingCount }}</td>
              <td class="p-2">{{ u.statistics.finishedExamCount }}</td>
              <td class="p-2">{{ u.statistics.examPassPercentage }}%</td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
    <div class="rounded-app border border-line bg-surface p-4">
      <h2 class="text-xl font-semibold">Группы</h2>
      <div class="mt-3 grid gap-3 md:grid-cols-2">
        <article v-for="g in groups" :key="g.id" class="rounded-app border border-line p-3">
          <h3 class="font-semibold">{{ g.name }}</h3>
          <p class="mt-1 text-sm text-muted">
            Сотрудников: {{ g.currentEmployeeCount }} (активных {{ g.currentActiveEmployeeCount }})
          </p>
          <p class="text-sm">
            Тренировок: {{ g.completedTrainingCount }} · экзаменов: {{ g.finishedExamCount }} ·
            сдано: {{ g.passedExamCount }}
          </p>
          <RouterLink
            class="text-sm text-secondary underline"
            :to="{ name: 'admin-group-statistics', params: { id: g.id } }"
            >Подробнее</RouterLink
          >
        </article>
      </div>
    </div>
  </section>
</template>
