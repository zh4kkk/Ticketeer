<script setup lang="ts">
import { useAuthStore } from '@/stores/auth'

const auth = useAuthStore()
</script>

<template>
  <section class="mx-auto max-w-3xl space-y-6">
    <div>
      <p class="text-sm font-semibold uppercase tracking-wider text-brand">Личный кабинет</p>
      <h1 class="mt-2 text-3xl font-bold text-ink">Профиль кассира</h1>
      <p class="mt-2 text-muted">Подтверждённые данные вашей учётной записи.</p>
    </div>

    <dl
      class="grid gap-4 rounded-app border border-line bg-surface p-5 shadow-sm sm:grid-cols-2 sm:p-6"
    >
      <div class="sm:col-span-2">
        <dt class="text-sm text-muted">Полное имя</dt>
        <dd class="mt-1 text-xl font-semibold text-ink">{{ auth.user?.fullName }}</dd>
      </div>
      <div>
        <dt class="text-sm text-muted">Логин</dt>
        <dd class="mt-1 font-medium text-ink">{{ auth.user?.login }}</dd>
      </div>
      <div>
        <dt class="text-sm text-muted">Роль</dt>
        <dd class="mt-1 font-medium text-ink">Кассир</dd>
      </div>
      <div class="sm:col-span-2">
        <dt class="text-sm text-muted">Группа</dt>
        <dd class="mt-1 font-medium text-ink">
          {{ auth.user?.groupName ?? 'Группа не назначена' }}
        </dd>
      </div>
    </dl>

    <div class="flex flex-wrap gap-3">
      <RouterLink
        class="rounded-app bg-brand px-4 py-2.5 text-sm font-semibold text-white hover:bg-brand-hover"
        :to="{ name: 'cashier-history' }"
        >История попыток</RouterLink
      >
      <RouterLink
        class="rounded-app border border-line bg-surface px-4 py-2.5 text-sm font-semibold text-ink hover:bg-canvas"
        :to="{ name: 'cashier-statistics' }"
        >Моя статистика</RouterLink
      >
    </div>
  </section>
</template>
