<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import { getAdminUserActivity, getAdminUserStatisticsById } from '@/api/statistics'
import { ApiError } from '@/api/http'
import type { ActivityResponse } from '@/types/statistics'
import type { UserStatisticsResponse } from '@/types/admin'
import ActivityChart from '@/components/statistics/ActivityChart.vue'
import AppAlert from '@/components/AppAlert.vue'
const route = useRoute(),
  id = computed(() => Number(route.params.id)),
  user = ref<UserStatisticsResponse | null>(null),
  activity = ref<ActivityResponse[]>([]),
  days = ref(30),
  error = ref(''),
  activityError = ref('')
async function load() {
  try {
    user.value = await getAdminUserStatisticsById(id.value)
    await loadActivity()
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить статистику.'
  }
}
async function loadActivity() {
  try {
    activity.value = await getAdminUserActivity(id.value, days.value)
  } catch (e) {
    activityError.value = e instanceof ApiError ? e.message : 'Не удалось загрузить активность.'
  }
}
onMounted(load)
</script>
<template>
  <section class="space-y-6">
    <h1 class="text-3xl font-bold">Статистика сотрудника</h1>
    <AppAlert v-if="error" tone="danger">{{ error }}</AppAlert>
    <div v-if="user" class="space-y-5">
      <div class="rounded-app border border-line bg-surface p-5">
        <h2 class="text-xl font-semibold">{{ user.fullName }}</h2>
        <p class="text-sm text-muted">
          {{ user.login }} · {{ user.groupName || 'Без группы' }} ·
          {{ user.isActive ? 'Активен' : 'Деактивирован' }}
        </p>
        <div class="mt-4 grid gap-3 sm:grid-cols-3">
          <div class="stat">
            <b>{{ user.statistics.totalAttempts }}</b
            ><span>Всего попыток</span>
          </div>
          <div class="stat">
            <b>{{ user.statistics.completedTrainingCount }}</b
            ><span>Тренировок</span>
          </div>
          <div class="stat">
            <b>{{ user.statistics.examPassPercentage }}%</b><span>Успешность экзаменов</span>
          </div>
          <div class="stat">
            <b>{{ user.statistics.correctAnswerPercentage }}%</b><span>Правильные ответы</span>
          </div>
          <div class="stat">
            <b>{{ user.statistics.totalPreparedTickets }}</b
            ><span>Подготовленных билетов</span>
          </div>
          <div class="stat">
            <b>{{ user.statistics.completedPreparedTickets }}</b
            ><span>Пройдено билетов</span>
          </div>
        </div>
        <RouterLink
          class="app-button-secondary mt-4"
          :to="{ name: 'admin-user-attempts', params: { id: user.userId } }"
          >История попыток</RouterLink
        >
      </div>
      <div class="rounded-app border border-line bg-surface p-5">
        <div class="flex items-center justify-between">
          <h2 class="text-xl font-semibold">Активность</h2>
          <select v-model="days" class="app-input max-w-32" @change="loadActivity">
            <option :value="7">7 дней</option>
            <option :value="30">30 дней</option>
            <option :value="90">90 дней</option>
          </select>
        </div>
        <AppAlert v-if="activityError" tone="danger">{{ activityError }}</AppAlert
        ><ActivityChart class="mt-4" :items="activity" />
      </div>
    </div>
  </section>
</template>
