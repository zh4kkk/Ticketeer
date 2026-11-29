<script setup lang="ts">
import { useAuthStore } from '@/stores/auth'
const auth = useAuthStore()
</script>

<template>
  <section>
    <p class="text-sm font-semibold uppercase tracking-wider text-brand">Административная панель</p>
    <h1 class="mt-2 text-3xl font-bold text-ink">Здравствуйте, {{ auth.user?.fullName }}</h1>
    <div class="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
      <RouterLink
        v-for="item in [
          { to: '/admin/users', label: 'Пользователи', text: 'Кассиры, группы и доступ' },
          { to: '/admin/groups', label: 'Группы', text: 'Учебные группы' },
          { to: '/admin/topics', label: 'Темы', text: 'Разделы учебной программы' },
          { to: '/admin/questions', label: 'Вопросы', text: 'Банк вопросов' },
          { to: '/admin/tickets', label: 'Билеты', text: 'Тренировочные билеты' },
          { to: '/admin/exams', label: 'Экзамены', text: 'Экзаменационные наборы' },
          { to: '/admin/statistics', label: 'Статистика', text: 'Сотрудники и группы' },
        ]"
        :key="item.to"
        :to="item.to"
        class="rounded-app border border-line bg-surface p-5 shadow-sm transition hover:border-brand"
        ><h2 class="font-semibold">{{ item.label }}</h2>
        <p class="mt-2 text-sm text-muted">{{ item.text }}</p></RouterLink
      >
    </div>
  </section>
</template>
