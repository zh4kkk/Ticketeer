<script setup lang="ts">
import { onMounted, ref, computed } from 'vue'
import { useRoute } from 'vue-router'
import { questionsApi, topicsApi } from '@/api/admin'
import { ApiError } from '@/api/http'
import type { QuestionListResponse, TopicResponse } from '@/types/admin'
import LoadingState from '@/components/LoadingState.vue'
import EmptyState from '@/components/EmptyState.vue'
import AppAlert from '@/components/AppAlert.vue'
const route = useRoute(),
  items = ref<QuestionListResponse[]>([]),
  topics = ref<TopicResponse[]>([]),
  loading = ref(true),
  error = ref(''),
  search = ref(''),
  topicId = ref<number | undefined>(route.query.topicId ? Number(route.query.topicId) : undefined)
const filtered = computed(() => items.value)
async function load() {
  loading.value = true
  try {
    ;[items.value, topics.value] = await Promise.all([
      questionsApi.list({ search: search.value, topicId: topicId.value }),
      topicsApi.list(''),
    ])
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить вопросы.'
  } finally {
    loading.value = false
  }
}
onMounted(load)
</script>
<template>
  <section class="space-y-5">
    <div class="flex items-center justify-between">
      <div>
        <p class="text-sm font-semibold uppercase tracking-wider text-brand">Учебные материалы</p>
        <h1 class="mt-1 text-3xl font-bold">Вопросы</h1>
      </div>
      <RouterLink class="app-button" :to="{ name: 'admin-question-new' }"
        >Создать вопрос</RouterLink
      >
    </div>
    <AppAlert v-if="error" tone="danger">{{ error }}</AppAlert>
    <div class="grid gap-3 md:grid-cols-[1fr_240px_auto]">
      <input v-model="search" class="app-input" placeholder="Поиск" @keyup.enter="load" /><select
        v-model="topicId"
        class="app-input"
      >
        <option :value="undefined">Все темы</option>
        <option v-for="t in topics" :key="t.id" :value="t.id">{{ t.name }}</option></select
      ><button class="app-button-secondary" @click="load">Найти</button>
    </div>
    <LoadingState v-if="loading" /><EmptyState
      v-else-if="!filtered.length"
      title="Вопросы не найдены"
    />
    <div v-else class="space-y-3">
      <article
        v-for="q in filtered"
        :key="q.id"
        class="rounded-app border border-line bg-surface p-4"
      >
        <div class="flex flex-wrap justify-between gap-3">
          <div>
            <h2 class="font-semibold">{{ q.text }}</h2>
            <p class="mt-1 text-sm text-muted">
              {{ q.topicName }} · вариантов: {{ q.answerOptionCount }}
            </p>
          </div>
          <RouterLink
            class="app-button-secondary"
            :to="{ name: 'admin-question-edit', params: { id: q.id } }"
            >Изменить</RouterLink
          >
        </div>
      </article>
    </div>
  </section>
</template>
