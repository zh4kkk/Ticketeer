<script setup lang="ts">
import AppHeader from '@/components/AppHeader.vue'
import AppIcon from '@/components/AppIcon.vue'

const links = [
  { label: 'Главная', to: '/admin', icon: 'home', exact: true },
  { label: 'Пользователи', to: '/admin/users', icon: 'users', exact: false },
  { label: 'Группы', to: '/admin/groups', icon: 'groups', exact: false },
  { label: 'Темы', to: '/admin/topics', icon: 'topics', exact: false },
  { label: 'Вопросы', to: '/admin/questions', icon: 'question', exact: false },
  { label: 'Билеты', to: '/admin/tickets', icon: 'ticket', exact: false },
  { label: 'Экзамены', to: '/admin/exams', icon: 'exam', exact: false },
  { label: 'Статистика', to: '/admin/statistics', icon: 'chart', exact: false },
] as const
</script>

<template>
  <div class="min-h-screen bg-canvas text-ink">
    <AppHeader title="Административная панель" />
    <div class="app-shell">
      <aside class="min-w-0 lg:sticky lg:top-23 lg:self-start">
        <p class="mb-2 hidden px-3 text-xs font-bold uppercase tracking-wider text-muted lg:block">
          Управление
        </p>
        <nav
          aria-label="Навигация администратора"
          class="mb-6 grid grid-cols-2 gap-1 rounded-app border border-line bg-surface p-2 shadow-sm sm:grid-cols-4 lg:mb-0 lg:grid-cols-1"
        >
          <RouterLink
            v-for="link in links"
            :key="link.to"
            class="nav-link"
            :active-class="link.exact ? undefined : 'nav-link-active'"
            :exact-active-class="link.exact ? 'nav-link-active' : undefined"
            :to="link.to"
          >
            <AppIcon :name="link.icon" class="h-5 w-5 shrink-0" />
            <span class="truncate">{{ link.label }}</span>
          </RouterLink>
        </nav>
      </aside>
      <main class="app-content"><RouterView /></main>
    </div>
  </div>
</template>
