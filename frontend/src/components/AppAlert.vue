<script setup lang="ts">
withDefaults(
  defineProps<{
    message?: string
    variant?: 'error' | 'info' | 'success'
    tone?: 'danger' | 'success' | 'info'
  }>(),
  { variant: 'error' },
)
</script>

<template>
  <div
    role="alert"
    class="rounded-app border px-4 py-3 text-sm"
    :class="{
      'border-red-200 bg-red-50 text-danger':
        variant !== 'success' && variant !== 'info' && tone !== 'success' && tone !== 'info',
      'border-secondary/25 bg-secondary-soft text-secondary': variant === 'info' || tone === 'info',
      'border-green-200 bg-green-50 text-success': variant === 'success' || tone === 'success',
    }"
  >
    <slot>{{ message }}</slot>
  </div>
</template>
