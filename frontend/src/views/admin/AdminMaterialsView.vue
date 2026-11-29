<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { examsApi, questionsApi, ticketsApi } from '@/api/admin'
import { ApiError } from '@/api/http'
import type { ExamListResponse, QuestionListResponse, TicketListResponse } from '@/types/admin'
import QuestionPicker from '@/components/admin/QuestionPicker.vue'
import AppAlert from '@/components/AppAlert.vue'
import AppButton from '@/components/AppButton.vue'
const route = useRoute(),
  router = useRouter(),
  kind = String(route.meta.entity) === 'exams' ? 'exam' : 'ticket',
  isExam = kind === 'exam'
const id = computed(() =>
    route.params.id && route.params.id !== 'new' ? Number(route.params.id) : null,
  ),
  editing = computed(() => route.params.id !== undefined),
  title = ref(''),
  description = ref(''),
  items = ref<(TicketListResponse | ExamListResponse)[]>([]),
  questions = ref<QuestionListResponse[]>([]),
  selected = ref<number[]>([]),
  search = ref(''),
  loading = ref(true),
  saving = ref(false),
  error = ref('')
const limit = computed(() => (isExam ? 10 : null))
const listTitle = isExam ? 'Экзамены' : 'Тренировочные билеты'
async function load() {
  loading.value = true
  try {
    questions.value = await questionsApi.list()
    if (editing.value && id.value) {
      const x = isExam ? await examsApi.get(id.value) : await ticketsApi.get(id.value)
      title.value = x.title
      description.value = x.description || ''
      selected.value = x.questions.map((q) => q.id)
    } else
      items.value = isExam
        ? await examsApi.list(search.value)
        : await ticketsApi.list({ search: search.value })
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить данные.'
  } finally {
    loading.value = false
  }
}
async function save() {
  if (!title.value.trim() || !selected.value.length || (isExam && selected.value.length !== 10)) {
    error.value = isExam
      ? 'Экзамен должен содержать ровно 10 вопросов.'
      : 'Выберите хотя бы один вопрос и укажите название.'
    return
  }
  saving.value = true
  try {
    const body = {
      title: title.value.trim(),
      description: description.value.trim() || null,
      questionIds: selected.value,
    }
    if (isExam) {
      if (id.value) await examsApi.update(id.value, body)
      else await examsApi.create(body)
    } else {
      if (id.value) await ticketsApi.update(id.value, body)
      else await ticketsApi.create(body)
    }
    await router.push({ name: isExam ? 'admin-exams' : 'admin-tickets' })
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось сохранить материал.'
  } finally {
    saving.value = false
  }
}
async function remove(item: TicketListResponse | ExamListResponse) {
  if (!confirm(`Удалить ${isExam ? 'экзамен' : 'билет'} «${item.title}»?`)) return
  try {
    if (isExam) await examsApi.remove(item.id)
    else await ticketsApi.remove(item.id)
    await load()
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось удалить материал.'
  }
}
onMounted(load)
</script>
<template>
  <section class="space-y-5">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <p class="text-sm font-semibold uppercase tracking-wider text-brand">Учебные материалы</p>
        <h1 class="mt-1 text-3xl font-bold">
          {{
            editing
              ? (id ? 'Редактирование' : 'Новый') + ' ' + (isExam ? 'экзамена' : 'билета')
              : listTitle
          }}
        </h1>
      </div>
      <RouterLink
        v-if="!editing"
        class="app-button"
        :to="{ name: isExam ? 'admin-exam-new' : 'admin-ticket-new' }"
        >Создать</RouterLink
      >
    </div>
    <AppAlert v-if="error" tone="danger">{{ error }}</AppAlert>
    <form v-if="editing" class="space-y-4" @submit.prevent="save">
      <label class="block text-sm font-semibold"
        >Название<input v-model="title" maxlength="300" class="app-input mt-1" required /></label
      ><label class="block text-sm font-semibold"
        >Описание<textarea
          v-model="description"
          maxlength="4000"
          rows="3"
          class="app-input mt-1"
        /></label
      ><QuestionPicker v-model="selected" :questions="questions" :max="limit" />
      <div class="flex gap-3">
        <AppButton type="submit" :loading="saving">Сохранить</AppButton
        ><RouterLink
          class="app-button-secondary"
          :to="{ name: isExam ? 'admin-exams' : 'admin-tickets' }"
          >Отмена</RouterLink
        >
      </div>
    </form>
    <template v-else
      ><div class="flex gap-3">
        <input
          v-model="search"
          class="app-input max-w-md"
          placeholder="Поиск"
          @keyup.enter="load"
        /><AppButton variant="secondary" @click="load">Найти</AppButton>
      </div>
      <div class="space-y-3">
        <p v-if="loading">Загрузка…</p>
        <p v-else-if="!items.length" class="text-muted">Материалы не найдены.</p>
        <article
          v-for="item in items"
          v-else
          :key="item.id"
          class="rounded-app border border-line bg-surface p-4"
        >
          <div class="flex justify-between gap-3">
            <div>
              <h2 class="font-semibold">{{ item.title }}</h2>
              <p class="text-sm text-muted">
                {{ item.description || 'Без описания' }} · вопросов: {{ item.questionCount }}
              </p>
            </div>
            <div class="flex gap-2">
              <RouterLink
                class="app-button-secondary"
                :to="{
                  name: isExam ? 'admin-exam-edit' : 'admin-ticket-edit',
                  params: { id: item.id },
                }"
                >Изменить</RouterLink
              ><button class="app-button-danger" @click="remove(item)">Удалить</button>
            </div>
          </div>
        </article>
      </div></template
    >
  </section>
</template>
