<script setup lang="ts">
import { computed, ref } from 'vue'
import type { QuestionListResponse } from '@/types/admin'
import AppButton from '@/components/AppButton.vue'

const props = withDefaults(
  defineProps<{
    questions: QuestionListResponse[]
    modelValue: number[]
    max?: number | null
    disabled?: boolean
  }>(),
  { max: null, disabled: false },
)
const emit = defineEmits<{ 'update:modelValue': [number[]] }>()
const search = ref('')
const topicId = ref<number | undefined>()
const topics = computed(() => {
  const values = new Map<number, string>()
  for (const question of props.questions) values.set(question.topicId, question.topicName)
  return [...values.entries()]
    .map(([id, name]) => ({ id, name }))
    .sort((a, b) => a.name.localeCompare(b.name, 'ru'))
})
const available = computed(() => {
  const term = search.value.trim().toLocaleLowerCase('ru')
  return props.questions.filter(
    (question) =>
      (topicId.value === undefined || question.topicId === topicId.value) &&
      (!term || question.text.toLocaleLowerCase('ru').includes(term)),
  )
})
const selected = (id: number) => props.modelValue.includes(id)
const add = (id: number) => {
  if (props.disabled || !Number.isInteger(id) || id <= 0 || selected(id)) return
  if (props.max !== null && props.modelValue.length >= props.max) return
  emit('update:modelValue', [...props.modelValue, id])
}
const remove = (id: number) => {
  if (props.disabled) return
  emit(
    'update:modelValue',
    props.modelValue.filter((x) => x !== id),
  )
}
const move = (index: number, delta: number) => {
  if (props.disabled || !Number.isInteger(index) || !Number.isInteger(delta)) return
  const next = index + delta
  if (index < 0 || index >= props.modelValue.length || next < 0 || next >= props.modelValue.length)
    return
  const ids = [...props.modelValue]
  const value = ids[index]
  if (value === undefined) return
  ids.splice(index, 1)
  ids.splice(next, 0, value)
  emit('update:modelValue', ids)
}
const question = (id: number) => props.questions.find((q) => q.id === id)
</script>
<template>
  <div class="grid gap-4 lg:grid-cols-2">
    <section class="rounded-app border border-line bg-surface p-4">
      <h3 class="font-semibold">Доступные вопросы</h3>
      <div class="mt-3 grid gap-2 sm:grid-cols-2">
        <input
          v-model="search"
          type="search"
          class="app-input"
          aria-label="Поиск доступных вопросов"
          placeholder="Поиск по тексту"
          :disabled="disabled"
        />
        <select
          v-model="topicId"
          class="app-input"
          aria-label="Фильтр доступных вопросов по теме"
          :disabled="disabled"
        >
          <option :value="undefined">Все темы</option>
          <option v-for="topic in topics" :key="topic.id" :value="topic.id">
            {{ topic.name }}
          </option>
        </select>
      </div>
      <p v-if="!available.length" class="mt-3 text-sm text-muted">Вопросы не найдены.</p>
      <ul v-else class="mt-3 max-h-96 space-y-2 overflow-y-auto">
        <li
          v-for="item in available"
          :key="item.id"
          class="flex flex-col items-start gap-3 rounded-app border border-line p-3 sm:flex-row"
        >
          <span class="min-w-0 flex-1 text-sm">{{ item.text }}</span>
          <AppButton
            type="button"
            variant="secondary"
            :disabled="
              disabled ||
              selected(item.id) ||
              (max !== null && max !== undefined && modelValue.length >= max)
            "
            @click="add(item.id)"
            class="shrink-0"
            >{{ selected(item.id) ? 'Добавлен' : 'Добавить' }}</AppButton
          >
        </li>
      </ul>
    </section>
    <section class="rounded-app border border-line bg-surface p-4">
      <h3 class="font-semibold">
        Выбрано {{ modelValue.length }}<span v-if="max !== null"> из {{ max }}</span>
      </h3>
      <p v-if="!modelValue.length" class="mt-3 text-sm text-muted">Добавьте вопросы из списка.</p>
      <ol v-else class="mt-3 space-y-2">
        <li
          v-for="(id, index) in modelValue"
          :key="id"
          class="grid grid-cols-[auto_minmax(0,1fr)] items-start gap-2 rounded-app border border-line p-3 sm:grid-cols-[auto_minmax(0,1fr)_auto]"
        >
          <span class="w-6 shrink-0 font-semibold">{{ index + 1 }}.</span
          ><span class="min-w-0 flex-1 text-sm">{{ question(id)?.text || `Вопрос #${id}` }}</span>
          <div class="col-start-2 flex flex-wrap gap-2 sm:col-start-3 sm:row-start-1">
            <button
              type="button"
              class="min-h-8 min-w-8 rounded-md text-secondary hover:bg-secondary-soft"
              :disabled="disabled || index === 0"
              @click="move(index, -1)"
              aria-label="Вверх"
            >
              ↑</button
            ><button
              type="button"
              class="min-h-8 min-w-8 rounded-md text-secondary hover:bg-secondary-soft"
              :disabled="disabled || index === modelValue.length - 1"
              @click="move(index, 1)"
              aria-label="Вниз"
            >
              ↓</button
            ><button
              type="button"
              class="min-h-8 rounded-md px-2 text-danger hover:bg-danger-soft"
              :disabled="disabled"
              @click="remove(id)"
            >
              Удалить
            </button>
          </div>
        </li>
      </ol>
    </section>
  </div>
</template>
