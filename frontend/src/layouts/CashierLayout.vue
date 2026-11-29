<script setup lang="ts">
import AppHeader from '@/components/AppHeader.vue'
import { useRoute } from 'vue-router'

const route = useRoute()
const activeSection = (
  section:
    'home' | 'topics' | 'tickets' | 'exams' | 'questions' | 'history' | 'statistics' | 'profile',
): boolean => {
  const name = String(route.name ?? '')
  if (section === 'home') return name === 'cashier-home'
  return name === `cashier-${section}` || name === `cashier-${section.slice(0, -1)}-detail`
}
</script>

<template>
  <div class="min-h-screen bg-canvas text-ink">
    <AppHeader title="Рабочее место кассира" />
    <div class="mx-auto flex max-w-7xl flex-col gap-6 px-4 py-6 sm:px-6 lg:flex-row lg:px-8">
      <nav aria-label="Навигация кассира" class="flex gap-2 overflow-x-auto lg:w-56 lg:flex-col">
        <RouterLink
          class="nav-link"
          :class="{ 'nav-link-active': activeSection('home') }"
          to="/cashier"
          >Главная</RouterLink
        >
        <RouterLink
          class="nav-link"
          :class="{ 'nav-link-active': activeSection('topics') }"
          to="/cashier/topics"
          >Темы</RouterLink
        >
        <RouterLink
          class="nav-link"
          :class="{ 'nav-link-active': activeSection('tickets') }"
          to="/cashier/tickets"
          >Тренировочные билеты</RouterLink
        >
        <RouterLink
          class="nav-link"
          :class="{ 'nav-link-active': activeSection('exams') }"
          to="/cashier/exams"
          >Экзамены</RouterLink
        >
        <RouterLink
          class="nav-link"
          :class="{ 'nav-link-active': activeSection('questions') }"
          to="/cashier/questions"
          >Вопросы</RouterLink
        >
        <RouterLink
          class="nav-link"
          :class="{ 'nav-link-active': activeSection('history') }"
          :to="{ name: 'cashier-history' }"
          >История</RouterLink
        >
        <RouterLink
          class="nav-link"
          :class="{ 'nav-link-active': activeSection('statistics') }"
          :to="{ name: 'cashier-statistics' }"
          >Статистика</RouterLink
        >
        <RouterLink
          class="nav-link"
          :class="{ 'nav-link-active': activeSection('profile') }"
          :to="{ name: 'cashier-profile' }"
          >Профиль</RouterLink
        >
      </nav>
      <main class="min-w-0 flex-1"><RouterView /></main>
    </div>
  </div>
</template>
