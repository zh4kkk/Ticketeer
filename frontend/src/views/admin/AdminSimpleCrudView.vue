<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ApiError } from '@/api/http'
import { groupsApi, topicsApi } from '@/api/admin'
import AppButton from '@/components/AppButton.vue'
import AppAlert from '@/components/AppAlert.vue'
import LoadingState from '@/components/LoadingState.vue'
import EmptyState from '@/components/EmptyState.vue'
import type { GroupResponse, TopicResponse } from '@/types/admin'
const route = useRoute()
const router = useRouter()
const entity = String(route.meta.entity || 'groups')
const isTopic = entity === 'topics'
const title = isTopic ? 'Темы' : 'Группы'
const list = ref<(GroupResponse | TopicResponse)[]>([])
const loading = ref(true)
const saving = ref(false)
const error = ref('')
const search = ref('')
const id = computed(() =>
  route.params.id && route.params.id !== 'new' ? Number(route.params.id) : null,
)
const editing = computed(() => route.params.id !== undefined)
const name = ref('')
const description = ref('')
const filtered = computed(() =>
  isTopic
    ? list.value.filter(
        (x) => !search.value || x.name.toLowerCase().includes(search.value.toLowerCase()),
      )
    : list.value,
)
async function load() {
  loading.value = true
  error.value = ''
  try {
    list.value = isTopic ? await topicsApi.list(search.value) : await groupsApi.list()
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить данные.'
  } finally {
    loading.value = false
  }
}
async function loadOne() {
  if (!id.value) return
  try {
    const value = isTopic ? await topicsApi.get(id.value) : await groupsApi.get(id.value)
    name.value = value.name
    description.value = value.description || ''
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить запись.'
  }
}
async function save() {
  if (!name.value.trim()) {
    error.value = 'Название обязательно.'
    return
  }
  saving.value = true
  error.value = ''
  try {
    const body = { name: name.value.trim(), description: description.value.trim() || null }
    if (id.value) {
      if (isTopic) await topicsApi.update(id.value, body)
      else await groupsApi.update(id.value, body)
    } else {
      if (isTopic) await topicsApi.create(body)
      else await groupsApi.create(body)
    }
    await router.push({ name: isTopic ? 'admin-topics' : 'admin-groups' })
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось сохранить запись.'
  } finally {
    saving.value = false
  }
}
async function remove(item: GroupResponse | TopicResponse) {
  if (!confirm(`Удалить ${isTopic ? 'тему' : 'группу'} «${item.name}»?`)) return
  try {
    if (isTopic) await topicsApi.remove(item.id)
    else await groupsApi.remove(item.id)
    await load()
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось удалить запись.'
  }
}
onMounted(() => {
  if (editing.value) void loadOne()
  else void load()
})
</script>
<template>
  <section class="space-y-5">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <p class="text-sm font-semibold uppercase tracking-wider text-brand">Администрирование</p>
        <h1 class="mt-1 text-3xl font-bold">
          {{
            editing
              ? id
                ? `Редактирование: ${title.slice(0, -1)}`
                : `Новая ${title.slice(0, -1).toLowerCase()}`
              : title
          }}
        </h1>
      </div>
      <RouterLink
        v-if="!editing"
        :to="{ name: isTopic ? 'admin-topic-new' : 'admin-group-new' }"
        class="app-button"
        >Создать</RouterLink
      >
    </div>
    <AppAlert v-if="error" tone="danger">{{ error }}</AppAlert>
    <form
      v-if="editing"
      class="max-w-2xl space-y-4 rounded-app border border-line bg-surface p-5"
      @submit.prevent="save"
    >
      <label class="block text-sm font-semibold"
        >Название<input v-model="name" maxlength="200" class="app-input mt-1" required /></label
      ><label class="block text-sm font-semibold"
        >Описание<textarea v-model="description" maxlength="2000" rows="5" class="app-input mt-1" />
      </label>
      <div class="flex gap-3">
        <AppButton type="submit" :loading="saving">Сохранить</AppButton
        ><RouterLink
          class="app-button-secondary"
          :to="{ name: isTopic ? 'admin-topics' : 'admin-groups' }"
          >Отмена</RouterLink
        >
      </div>
    </form>
    <template v-else
      ><div class="flex gap-3">
        <input
          v-if="isTopic"
          v-model="search"
          class="app-input max-w-md"
          placeholder="Поиск тем"
          @input="load"
        /><AppButton variant="secondary" @click="load">Обновить</AppButton>
      </div>
      <LoadingState v-if="loading" /><EmptyState v-else-if="!filtered.length" title="Записей нет" />
      <div v-else class="grid gap-3 md:grid-cols-2">
        <article
          v-for="item in filtered"
          :key="item.id"
          class="rounded-app border border-line bg-surface p-4"
        >
          <h2 class="font-semibold">{{ item.name }}</h2>
          <p class="mt-2 text-sm text-muted">{{ item.description || 'Описание не задано.' }}</p>
          <div class="mt-4 flex gap-2">
            <RouterLink
              class="app-button-secondary"
              :to="{
                name: isTopic ? 'admin-topic-edit' : 'admin-group-edit',
                params: { id: item.id },
              }"
              >Изменить</RouterLink
            ><button class="app-button-danger" @click="remove(item)">Удалить</button
            ><RouterLink
              v-if="isTopic"
              class="app-button-secondary"
              :to="{ name: 'admin-questions', query: { topicId: item.id } }"
              >Вопросы</RouterLink
            >
          </div>
        </article>
      </div></template
    >
  </section>
</template>
