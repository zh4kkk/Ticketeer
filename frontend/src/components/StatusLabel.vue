<script setup lang="ts">
defineProps<{ completed: boolean }>()
</script>
<template>
  <span
    class="inline-flex rounded-full border px-2.5 py-1 text-xs font-semibold"
    :class="
      completed
        ? 'border-success/20 bg-success-soft text-success'
        : 'border-line bg-canvas text-muted'
    "
    >{{ completed ? 'Пройден' : 'Не пройден' }}</span
  >
</template>
