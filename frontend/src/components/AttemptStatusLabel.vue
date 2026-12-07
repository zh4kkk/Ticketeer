<script setup lang="ts">
import { computed } from 'vue'
import type { AttemptHistoryItem } from '@/types/attempts'
import { attemptStatusLabel, attemptStatusTone } from '@/utils/attempts'

const props = defineProps<{
  attempt: Pick<AttemptHistoryItem, 'kind' | 'status' | 'isPassed'>
}>()
const tone = computed(() => attemptStatusTone(props.attempt))
</script>

<template>
  <span
    class="inline-flex rounded-full border px-2.5 py-1 text-xs font-semibold"
    :class="{
      'border-success/20 bg-success-soft text-success': tone === 'success',
      'border-danger/20 bg-danger-soft text-danger': tone === 'danger',
      'border-warning/20 bg-warning-soft text-warning': tone === 'warning',
      'border-line bg-canvas text-muted': tone === 'neutral',
    }"
  >
    {{ attemptStatusLabel(attempt) }}
  </span>
</template>
