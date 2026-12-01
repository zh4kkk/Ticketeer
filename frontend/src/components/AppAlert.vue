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
    class="rounded-app border px-4 py-3 text-sm"
    :class="{
      'border-red-200 bg-red-50 text-danger': variant === 'error',
      'border-secondary/25 bg-secondary-soft text-secondary': variant === 'info',
      'border-green-200 bg-green-50 text-success': variant === 'success',
    }"
  >
    <slot>{{ message }}</slot>
  </div>
</template>
