<script setup lang="ts">
import { useAuthStore } from '@/stores/auth'
import AppIcon from '@/components/AppIcon.vue'
const auth = useAuthStore()
</script>

<template>
  <section class="space-y-7">
    <div class="rounded-[1.1rem] border border-line bg-surface p-5 shadow-sm sm:p-7">
      <p class="page-eyebrow">Административная панель</p>
      <h1 class="page-title">Здравствуйте, {{ auth.user?.fullName }}</h1>
      <p class="page-description">Управление учебными материалами, сотрудниками и результатами.</p>
    </div>
    <div class="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
      <RouterLink
        v-for="item in [
          {
            to: '/admin/users',
            label: 'Пользователи',
            text: 'Кассиры, группы и доступ',
            icon: 'users',
          },
          { to: '/admin/groups', label: 'Группы', text: 'Учебные группы', icon: 'groups' },
          { to: '/admin/topics', label: 'Темы', text: 'Разделы учебной программы', icon: 'topics' },
          { to: '/admin/questions', label: 'Вопросы', text: 'Банк вопросов', icon: 'question' },
          { to: '/admin/tickets', label: 'Билеты', text: 'Тренировочные билеты', icon: 'ticket' },
          { to: '/admin/exams', label: 'Экзамены', text: 'Экзаменационные наборы', icon: 'exam' },
          {
            to: '/admin/statistics',
            label: 'Статистика',
            text: 'Сотрудники и группы',
            icon: 'chart',
          },
        ] as const"
        :key="item.to"
        :to="item.to"
        class="rounded-app border border-line bg-surface p-5 shadow-sm transition hover:-translate-y-0.5 hover:border-brand hover:shadow-md"
        ><span class="grid h-10 w-10 place-items-center rounded-app bg-brand-soft text-brand">
          <AppIcon :name="item.icon" class="h-5 w-5" />
        </span>
        <h2 class="mt-4 font-semibold">{{ item.label }}</h2>
        <p class="mt-1 text-sm leading-6 text-muted">{{ item.text }}</p></RouterLink
      >
    </div>
  </section>
</template>
