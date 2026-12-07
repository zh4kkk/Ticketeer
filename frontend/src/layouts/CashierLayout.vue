<script setup lang="ts">
import { useRoute } from 'vue-router'
import AppHeader from '@/components/AppHeader.vue'
import AppIcon from '@/components/AppIcon.vue'

const route = useRoute()
const links = [
  { label: 'Главная', name: 'cashier-home', section: 'home', icon: 'home' },
  { label: 'Темы', name: 'cashier-topics', section: 'topics', icon: 'book' },
  { label: 'Вопросы', name: 'cashier-questions', section: 'questions', icon: 'question' },
  { label: 'Билеты', name: 'cashier-tickets', section: 'tickets', icon: 'ticket' },
  { label: 'Экзамены', name: 'cashier-exams', section: 'exams', icon: 'exam' },
  { label: 'История', name: 'cashier-history', section: 'history', icon: 'history' },
  { label: 'Статистика', name: 'cashier-statistics', section: 'statistics', icon: 'chart' },
  { label: 'Профиль', name: 'cashier-profile', section: 'profile', icon: 'profile' },
] as const

function isActive(section: string): boolean {
  const name = String(route.name ?? '')
  if (section === 'home') return name === 'cashier-home'
  if (section === 'tickets') return name === 'cashier-tickets' || name === 'cashier-ticket-detail'
  if (section === 'questions')
    return name === 'cashier-questions' || name === 'cashier-question-detail'
  if (section === 'exams') return name === 'cashier-exams' || name === 'cashier-exam-detail'
  if (section === 'history') return name === 'cashier-history' || name.includes('attempt')
  return name === `cashier-${section}`
}
</script>

<template>
  <div class="min-h-screen bg-canvas text-ink">
    <AppHeader title="Рабочее место кассира" />
    <div class="app-shell">
      <aside class="min-w-0 lg:sticky lg:top-40 lg:self-start">
        <p class="mb-2 hidden px-3 text-xs font-bold uppercase tracking-wider text-muted lg:block">
          Обучение
        </p>
        <nav
          aria-label="Навигация кассира"
          class="mb-6 grid grid-cols-2 gap-1 rounded-app border border-line bg-surface p-2 shadow-sm sm:grid-cols-4 lg:mb-0 lg:grid-cols-1"
        >
          <RouterLink
            v-for="link in links"
            :key="link.name"
            class="nav-link"
            :class="{ 'nav-link-active': isActive(link.section) }"
            :to="{ name: link.name }"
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
