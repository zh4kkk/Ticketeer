<script setup lang="ts">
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
const selected = (id: number) => props.modelValue.includes(id)
const add = (id: number) => {
  if (
    !selected(id) &&
    !props.disabled &&
    (props.max === null || props.modelValue.length < props.max)
  )
    emit('update:modelValue', [...props.modelValue, id])
}
const remove = (id: number) =>
  emit(
    'update:modelValue',
    props.modelValue.filter((x) => x !== id),
  )
const move = (index: number, delta: number) => {
  const next = index + delta
  if (next < 0 || next >= props.modelValue.length) return
  const ids = [...props.modelValue]
  const value = ids[index]!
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
      <p v-if="!questions.length" class="mt-3 text-sm text-muted">Вопросы не найдены.</p>
      <ul v-else class="mt-3 max-h-96 space-y-2 overflow-y-auto">
        <li
          v-for="item in questions"
          :key="item.id"
          class="flex items-start gap-3 rounded-app border border-line p-3"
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
          class="flex items-start gap-2 rounded-app border border-line p-3"
        >
          <span class="w-6 shrink-0 font-semibold">{{ index + 1 }}.</span
          ><span class="min-w-0 flex-1 text-sm">{{ question(id)?.text || `Вопрос #${id}` }}</span>
          <div class="flex shrink-0 gap-1">
            <button
              class="text-secondary"
              :disabled="disabled || index === 0"
              @click="move(index, -1)"
              aria-label="Вверх"
            >
              ↑</button
            ><button
              class="text-secondary"
              :disabled="disabled || index === modelValue.length - 1"
              @click="move(index, 1)"
              aria-label="Вниз"
            >
              ↓</button
            ><button class="text-danger" :disabled="disabled" @click="remove(id)">Удалить</button>
          </div>
        </li>
      </ol>
    </section>
  </div>
</template>
