<script setup lang="ts">
import { computed } from 'vue'
import type { ActivityResponse } from '@/types/statistics'

const props = defineProps<{ items: ActivityResponse[] }>()
const maximum = computed(() =>
  Math.max(
    1,
    ...props.items.flatMap((item) => [
      item.loginCount,
      item.completedTrainingCount,
      item.finishedExamCount,
    ]),
  ),
)
const hasActivity = computed(() =>
  props.items.some(
    (item) => item.loginCount || item.completedTrainingCount || item.finishedExamCount,
  ),
)

function height(value: number): string {
  return value === 0 ? '0%' : `${(value / maximum.value) * 100}%`
}

function dateLabel(value: string): string {
  const [, month = '', day = ''] = value.split('-')
  return `${day}.${month}`
}
</script>

<template>
  <div v-if="hasActivity" class="space-y-4">
    <div class="flex flex-wrap gap-x-5 gap-y-2 text-xs font-medium text-muted" aria-label="Легенда">
      <span class="inline-flex items-center gap-2"
        ><span class="h-3 w-3 rounded-sm bg-secondary" />Входы</span
      >
      <span class="inline-flex items-center gap-2"
        ><span class="h-3 w-3 rounded-sm bg-brand" />Тренировки</span
      >
      <span class="inline-flex items-center gap-2"
        ><span class="h-3 w-3 rounded-sm bg-graphite" />Экзамены</span
      >
    </div>
    <div class="max-w-full overflow-x-auto pb-2">
      <div
        class="flex h-60 items-stretch gap-2 border-b border-line"
        :style="{ minWidth: `${Math.max(560, items.length * 24)}px` }"
      >
        <div
          v-for="(item, index) in items"
          :key="item.date"
          class="flex min-w-4 flex-1 flex-col items-center self-stretch"
        >
          <div class="flex h-full w-full flex-col">
            <div
              class="flex min-h-0 flex-1 items-end justify-center gap-px"
              :aria-label="`${item.date}: входов ${item.loginCount}, тренировок ${item.completedTrainingCount}, экзаменов ${item.finishedExamCount}`"
            >
              <span
                class="w-1/3 min-w-1 rounded-t-sm bg-secondary"
                :style="{ height: height(item.loginCount) }"
              />
              <span
                class="w-1/3 min-w-1 rounded-t-sm bg-brand"
                :style="{ height: height(item.completedTrainingCount) }"
              />
              <span
                class="w-1/3 min-w-1 rounded-t-sm bg-graphite"
                :style="{ height: height(item.finishedExamCount) }"
              />
            </div>
            <div class="h-6 pt-2 text-center text-[0.65rem] text-muted">
              <span
                v-if="
                  index === 0 ||
                  index === items.length - 1 ||
                  index % Math.ceil(items.length / 7) === 0
                "
                class="whitespace-nowrap"
                >{{ dateLabel(item.date) }}</span
              >
            </div>
          </div>
        </div>
      </div>
    </div>
    <details>
      <summary class="cursor-pointer text-sm font-semibold text-secondary">
        Точные значения по дням
      </summary>
      <div class="mt-3 max-h-72 overflow-auto rounded-app border border-line">
        <table class="w-full border-collapse text-left text-sm">
          <thead class="sticky top-0 bg-canvas text-muted">
            <tr>
              <th class="p-2">Дата</th>
              <th class="p-2">Входы</th>
              <th class="p-2">Тренировки</th>
              <th class="p-2">Экзамены</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="item in items" :key="item.date" class="border-t border-line">
              <td class="p-2">{{ item.date }}</td>
              <td class="p-2">{{ item.loginCount }}</td>
              <td class="p-2">{{ item.completedTrainingCount }}</td>
              <td class="p-2">{{ item.finishedExamCount }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </details>
  </div>
  <p v-else class="rounded-app bg-canvas p-4 text-sm text-muted">
    За выбранный период учебной активности и входов нет.
  </p>
</template>
