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
    class="inline-flex rounded-full px-2.5 py-1 text-xs font-semibold"
    :class="{
      'bg-success-soft text-success': tone === 'success',
      'bg-danger-soft text-danger': tone === 'danger',
      'bg-warning-soft text-warning': tone === 'warning',
      'bg-canvas text-muted': tone === 'neutral',
    }"
  >
    {{ attemptStatusLabel(attempt) }}
  </span>
</template>
