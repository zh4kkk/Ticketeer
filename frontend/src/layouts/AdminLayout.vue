<script setup lang="ts">
import AppHeader from '@/components/AppHeader.vue'
</script>

<template>
  <div class="min-h-screen bg-canvas text-ink">
    <AppHeader title="Административная панель" />
    <div class="mx-auto flex max-w-7xl flex-col gap-6 px-4 py-6 sm:px-6 lg:flex-row lg:px-8">
      <nav
        aria-label="Навигация администратора"
        class="flex gap-2 overflow-x-auto lg:w-52 lg:flex-col"
      >
        <RouterLink class="nav-link" active-class="nav-link-active" to="/admin">Главная</RouterLink>
        <RouterLink class="nav-link" active-class="nav-link-active" to="/admin/users"
          >Пользователи</RouterLink
        >
        <RouterLink class="nav-link" active-class="nav-link-active" to="/admin/groups"
          >Группы</RouterLink
        >
        <RouterLink class="nav-link" active-class="nav-link-active" to="/admin/topics"
          >Темы</RouterLink
        >
        <RouterLink class="nav-link" active-class="nav-link-active" to="/admin/questions"
          >Вопросы</RouterLink
        >
        <RouterLink class="nav-link" active-class="nav-link-active" to="/admin/tickets"
          >Билеты</RouterLink
        >
        <RouterLink class="nav-link" active-class="nav-link-active" to="/admin/exams"
          >Экзамены</RouterLink
        >
        <RouterLink class="nav-link" active-class="nav-link-active" to="/admin/statistics"
          >Статистика</RouterLink
        >
      </nav>
      <main class="min-w-0 flex-1"><RouterView /></main>
    </div>
  </div>
</template>
