<script setup lang="ts">
withDefaults(
  defineProps<{
    message?: string
    variant?: 'error' | 'info' | 'success'
  }>(),
  { variant: 'error' },
)
</script>

<template>
  <div
    role="alert"
    class="flex items-start gap-3 rounded-app border px-4 py-3 text-sm leading-6"
    :class="{
      'border-red-200 bg-red-50 text-danger': variant === 'error',
      'border-secondary/25 bg-secondary-soft text-secondary': variant === 'info',
      'border-green-200 bg-green-50 text-success': variant === 'success',
    }"
  >
    <span class="mt-2 h-2 w-2 shrink-0 rounded-full bg-current" aria-hidden="true" />
    <span class="min-w-0"
      ><slot>{{ message }}</slot></span
    >
  </div>
</template>
