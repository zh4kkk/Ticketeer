<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { questionsApi, topicsApi } from '@/api/admin'
import { ApiError } from '@/api/http'
import type { TopicResponse } from '@/types/admin'
import AppButton from '@/components/AppButton.vue'
import AppAlert from '@/components/AppAlert.vue'
const route = useRoute(),
  router = useRouter(),
  id = computed(() =>
    route.params.id && route.params.id !== 'new' ? Number(route.params.id) : null,
  ),
  topics = ref<TopicResponse[]>([]),
  topicId = ref<number | undefined>(),
  text = ref(''),
  options = ref<{ key: number; text: string; isCorrect: boolean }[]>([]),
  nextKey = ref(1),
  error = ref(''),
  saving = ref(false)
const editing = computed(() => id.value !== null)
function add() {
  options.value.push({ key: nextKey.value++, text: '', isCorrect: false })
}
function remove(i: number) {
  options.value.splice(i, 1)
}
async function load() {
  try {
    topics.value = await topicsApi.list('')
    if (id.value) {
      const q = await questionsApi.get(id.value)
      topicId.value = q.topicId
      text.value = q.text
      options.value = q.answerOptions.map((x) => ({
        key: nextKey.value++,
        text: x.text,
        isCorrect: x.isCorrect,
      }))
    } else add()
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить вопрос.'
  }
}
async function save() {
  const valid = options.value.filter((x) => x.text.trim())
  if (
    !topicId.value ||
    !text.value.trim() ||
    valid.length < 2 ||
    valid.filter((x) => x.isCorrect).length !== 1
  ) {
    error.value = 'Укажите тему, текст, минимум два непустых варианта и ровно один правильный.'
    return
  }
  saving.value = true
  try {
    await (id.value
      ? questionsApi.update(id.value, {
          topicId: topicId.value,
          text: text.value.trim(),
          answerOptions: valid.map((x) => ({ text: x.text.trim(), isCorrect: x.isCorrect })),
        })
      : questionsApi.create({
          topicId: topicId.value,
          text: text.value.trim(),
          answerOptions: valid.map((x) => ({ text: x.text.trim(), isCorrect: x.isCorrect })),
        }))
    await router.push({ name: 'admin-questions' })
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось сохранить вопрос.'
  } finally {
    saving.value = false
  }
}
onMounted(load)
</script>
<template>
  <section class="max-w-3xl space-y-5">
    <h1 class="text-3xl font-bold">{{ editing ? 'Редактирование вопроса' : 'Новый вопрос' }}</h1>
    <AppAlert v-if="error" tone="danger">{{ error }}</AppAlert>
    <form class="space-y-4 rounded-app border border-line bg-surface p-5" @submit.prevent="save">
      <label class="block text-sm font-semibold"
        >Тема<select v-model="topicId" class="app-input mt-1" required>
          <option :value="undefined">Выберите тему</option>
          <option v-for="t in topics" :key="t.id" :value="t.id">{{ t.name }}</option>
        </select></label
      ><label class="block text-sm font-semibold"
        >Текст вопроса<textarea
          v-model="text"
          maxlength="10000"
          rows="5"
          class="app-input mt-1"
          required
        />
      </label>
      <div>
        <div class="flex items-center justify-between">
          <h2 class="font-semibold">Варианты ответа</h2>
          <button type="button" class="app-button-secondary" @click="add">Добавить</button>
        </div>
        <div v-for="(o, i) in options" :key="o.key" class="mt-2 flex items-center gap-2">
          <input v-model="o.isCorrect" type="radio" name="correct" :value="true" /><input
            v-model="o.text"
            maxlength="2000"
            class="app-input"
            :placeholder="`Вариант ${i + 1}`"
          /><button type="button" class="app-button-danger" @click="remove(i)">Удалить</button>
        </div>
      </div>
      <div class="flex gap-3">
        <AppButton type="submit" :loading="saving">Сохранить</AppButton
        ><RouterLink class="app-button-secondary" :to="{ name: 'admin-questions' }"
          >Отмена</RouterLink
        >
      </div>
    </form>
  </section>
</template>
