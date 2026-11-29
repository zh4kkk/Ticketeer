<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import { getAdminUserAttempts } from '@/api/statistics'
import { ApiError } from '@/api/http'
import type { AttemptHistoryItem } from '@/types/attempts'
import CatalogPagination from '@/components/CatalogPagination.vue'
const route = useRoute(),
  id = Number(route.params.id),
  items = ref<AttemptHistoryItem[]>([]),
  page = ref(1),
  pageSize = 20,
  total = ref(0),
  error = ref('')
async function load() {
  try {
    const r = await getAdminUserAttempts(id, { page: page.value, pageSize })
    items.value = r.items
    total.value = r.totalCount
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить историю.'
  }
}
onMounted(load)
</script>
<template>
  <section class="space-y-5">
    <h1 class="text-3xl font-bold">История попыток сотрудника</h1>
    <p v-if="error" class="text-danger">{{ error }}</p>
    <div v-if="items.length" class="space-y-3">
      <article v-for="a in items" :key="a.id" class="rounded-app border border-line bg-surface p-4">
        <div class="flex justify-between gap-3">
          <div>
            <h2 class="font-semibold">
              {{ a.kind === 1 ? 'Экзамен' : 'Тренировка' }} ·
              {{
                a.status === 0
                  ? 'В процессе'
                  : a.status === 3
                    ? 'Время истекло'
                    : a.isPassed === true
                      ? 'Экзамен сдан'
                      : a.isPassed === false
                        ? 'Экзамен не сдан'
                        : 'Завершено'
              }}
            </h2>
            <p class="text-sm text-muted">
              {{ a.examTitle || a.ticketTitle || 'Материал удалён' }} ·
              {{ a.correctAnswers }} правильных, {{ a.wrongAnswers }} ошибок
            </p>
          </div>
          <RouterLink
            class="app-button-secondary"
            :to="{ name: 'admin-attempt-detail', params: { userId: id, attemptId: a.id } }"
            >Подробнее</RouterLink
          >
        </div>
      </article>
    </div>
    <p v-else class="text-muted">Попыток нет.</p>
    <CatalogPagination
      v-if="total > pageSize"
      v-model:page="page"
      :page-size="pageSize"
      :total="total"
      @update:page="load"
    />
  </section>
</template>
