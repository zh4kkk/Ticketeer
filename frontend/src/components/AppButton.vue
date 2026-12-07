<script setup lang="ts">
withDefaults(
  defineProps<{
    type?: 'button' | 'submit' | 'reset'
    loading?: boolean
    disabled?: boolean
    variant?: 'primary' | 'secondary'
  }>(),
  { type: 'button', variant: 'primary' },
)
</script>

<template>
  <button
    :type="type"
    :disabled="disabled || loading"
    class="inline-flex min-h-11 items-center justify-center gap-2 rounded-app border border-transparent px-4 py-2.5 text-sm font-semibold leading-5 no-underline transition disabled:cursor-not-allowed disabled:opacity-60"
    :class="
      variant === 'primary'
        ? 'bg-brand text-white shadow-sm hover:bg-brand-hover'
        : 'border-line bg-surface text-ink hover:border-gray-400 hover:bg-canvas'
    "
  >
    <span v-if="loading" class="app-spinner h-4 w-4" aria-hidden="true" />
    <slot />
  </button>
</template>
