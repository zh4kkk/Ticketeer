<script setup lang="ts">
import { ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import AppButton from './AppButton.vue'

defineProps<{ title: string }>()
const auth = useAuthStore()
const route = useRoute()
const router = useRouter()
const searchKind = ref<'questions' | 'tickets'>('questions')
const search = ref('')

watch(
  () => [route.name, route.query.search] as const,
  ([name, query]) => {
    if (name === 'cashier-questions') searchKind.value = 'questions'
    else if (name === 'cashier-tickets') searchKind.value = 'tickets'
    search.value = typeof query === 'string' ? query : ''
  },
  { immediate: true },
)

function submitSearch(): void {
  const value = search.value.trim().slice(0, 200)
  void router.push({
    name: searchKind.value === 'questions' ? 'cashier-questions' : 'cashier-tickets',
    query: value ? { search: value } : {},
  })
}

function logout(): void {
  auth.logout()
  void router.push({ name: 'login' })
}
</script>

<template>
  <header class="border-b border-line bg-surface">
    <div
      class="mx-auto flex max-w-7xl items-center justify-between gap-4 px-4 py-4 sm:px-6 lg:px-8"
    >
      <div>
        <RouterLink class="text-lg font-bold text-ink" :to="auth.isAdmin ? '/admin' : '/cashier'"
          >Ticketeer</RouterLink
        >
        <p class="hidden text-xs text-muted sm:block">{{ title }}</p>
      </div>
      <div class="flex items-center gap-3">
        <span class="hidden text-sm text-muted sm:block">{{ auth.user?.fullName }}</span>
        <AppButton variant="secondary" @click="logout">Выйти</AppButton>
      </div>
    </div>
    <div
      v-if="auth.isCashier"
      class="mx-auto flex max-w-7xl flex-col gap-3 px-4 pb-3 sm:px-6 lg:flex-row lg:items-center lg:px-8"
    >
      <form class="flex min-w-0 flex-1 gap-2" role="search" @submit.prevent="submitSearch">
        <label class="sr-only" for="header-search-kind">Область поиска</label>
        <select id="header-search-kind" v-model="searchKind" class="app-input w-32 shrink-0">
          <option value="questions">Вопросы</option>
          <option value="tickets">Билеты</option>
        </select>
        <label class="sr-only" for="header-search">Поисковый запрос</label>
        <input
          id="header-search"
          v-model="search"
          class="app-input min-w-0"
          maxlength="200"
          placeholder="Поиск"
        />
        <button class="app-button shrink-0" type="submit">Найти</button>
      </form>
      <nav aria-label="Быстрые действия кассира" class="flex gap-2 overflow-x-auto">
        <RouterLink class="nav-link" active-class="nav-link-active" to="/cashier/questions"
          >Вопросы</RouterLink
        >
        <RouterLink class="nav-link" active-class="nav-link-active" to="/cashier/tickets"
          >Билеты</RouterLink
        >
        <RouterLink class="nav-link" active-class="nav-link-active" to="/cashier/profile"
          >Профиль</RouterLink
        >
      </nav>
    </div>
  </header>
</template>
