<script setup lang="ts">
withDefaults(defineProps<{ title?: string; message?: string }>(), {
  title: 'Ничего не найдено',
  message: 'Записей нет.',
})
</script>
<template>
  <div class="rounded-app border border-dashed border-line bg-surface px-5 py-10 text-center">
    <span
      class="mx-auto grid h-10 w-10 place-items-center rounded-full bg-canvas text-lg text-muted"
      aria-hidden="true"
      >—</span
    >
    <h2 class="mt-3 font-semibold text-ink">{{ title }}</h2>
    <p class="mx-auto mt-2 max-w-lg text-sm leading-6 text-muted">{{ message }}</p>
  </div>
</template>
