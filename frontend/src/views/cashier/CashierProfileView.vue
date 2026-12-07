<script setup lang="ts">
import { useAuthStore } from '@/stores/auth'

const auth = useAuthStore()
</script>

<template>
  <section class="mx-auto max-w-3xl space-y-6">
    <div>
      <p class="page-eyebrow">Личный кабинет</p>
      <h1 class="page-title">Профиль кассира</h1>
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
      <RouterLink class="app-button" :to="{ name: 'cashier-history' }">История попыток</RouterLink>
      <RouterLink class="app-button-secondary" :to="{ name: 'cashier-statistics' }"
        >Моя статистика</RouterLink
      >
    </div>
  </section>
</template>
