<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import { getAdminAttempt } from '@/api/statistics'
import { ApiError } from '@/api/http'
import type { AttemptResponse } from '@/types/attempts'
const route = useRoute(),
  attempt = ref<AttemptResponse | null>(null),
  error = ref('')
onMounted(async () => {
  try {
    attempt.value = await getAdminAttempt(
      Number(route.params.userId),
      Number(route.params.attemptId),
    )
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Попытка не найдена.'
  }
})
</script>
<template>
  <section class="space-y-5">
    <h1 class="text-3xl font-bold">Подробности попытки</h1>
    <p v-if="error" class="text-danger">{{ error }}</p>
    <div v-if="attempt" class="space-y-3">
      <p class="text-muted">
        {{ attempt.kind === 1 ? 'Экзамен' : 'Тренировка' }} ·
        {{
          attempt.status === 0 ? 'В процессе' : attempt.status === 3 ? 'Время истекло' : 'Завершена'
        }}
        · правильных {{ attempt.correctAnswers }}, ошибок {{ attempt.wrongAnswers }}
      </p>
      <details
        v-for="(q, i) in attempt.questions"
        :key="q.id"
        class="rounded-app border border-line bg-surface p-4"
      >
        <summary class="cursor-pointer font-semibold">{{ i + 1 }}. {{ q.questionText }}</summary>
        <ul class="mt-3 space-y-1 text-sm">
          <li
            v-for="o in q.options"
            :key="o.position"
            :class="o.position === q.selectedOptionPosition ? 'font-semibold text-secondary' : ''"
          >
            {{ o.text }} <span v-if="o.position === q.selectedOptionPosition">— выбран</span>
          </li>
        </ul>
      </details>
    </div>
  </section>
</template>
