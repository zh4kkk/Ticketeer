<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import { getAdminGroupStatisticsById } from '@/api/statistics'
import { ApiError } from '@/api/http'
import type { GroupStatisticsResponse } from '@/types/admin'
const route = useRoute(),
  group = ref<GroupStatisticsResponse | null>(null),
  error = ref('')
onMounted(async () => {
  try {
    group.value = await getAdminGroupStatisticsById(Number(route.params.id))
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить статистику группы.'
  }
})
</script>
<template>
  <section class="space-y-5">
    <h1 class="text-3xl font-bold">Статистика группы</h1>
    <p v-if="error" class="text-danger">{{ error }}</p>
    <div v-if="group" class="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
      <div
        v-for="item in [
          { l: 'Сотрудники', v: group.currentEmployeeCount },
          { l: 'Активные', v: group.currentActiveEmployeeCount },
          { l: 'Тренировки', v: group.completedTrainingCount },
          { l: 'Экзамены', v: group.finishedExamCount },
          { l: 'Сдано экзаменов', v: group.passedExamCount },
          { l: 'Не сдано', v: group.failedExamCount },
          { l: 'Правильные ответы', v: `${group.correctAnswerPercentage}%` },
          { l: 'Успешность экзаменов', v: `${group.examPassPercentage}%` },
        ]"
        :key="item.l"
        class="rounded-app border border-line bg-surface p-4"
      >
        <b class="block text-2xl">{{ item.v }}</b
        ><span class="text-sm text-muted">{{ item.l }}</span>
      </div>
    </div>
  </section>
</template>
