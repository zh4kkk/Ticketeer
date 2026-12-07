<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import AppButton from './AppButton.vue'
import AppIcon from './AppIcon.vue'

defineProps<{ title: string }>()
const auth = useAuthStore()
const route = useRoute()
const router = useRouter()
const searchKind = ref<'questions' | 'tickets'>('questions')
const search = ref('')
const initials = computed(() =>
  (auth.user?.fullName ?? '')
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toLocaleUpperCase('ru'))
    .join(''),
)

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
  <header
    class="relative z-30 border-b border-line bg-surface/95 shadow-sm backdrop-blur sm:sticky sm:top-0"
  >
    <div class="mx-auto flex max-w-[90rem] items-center gap-3 px-4 py-3 sm:px-6 lg:px-8">
      <RouterLink
        class="flex min-w-0 items-center gap-3 no-underline"
        :to="auth.isAdmin ? '/admin' : '/cashier'"
        aria-label="Ticketeer — на главную"
      >
        <span
          class="grid h-10 w-10 shrink-0 place-items-center rounded-[0.8rem] bg-brand text-lg font-black text-white shadow-sm"
          aria-hidden="true"
          >T</span
        >
        <span class="min-w-0">
          <span class="block text-lg font-extrabold leading-5 tracking-tight text-ink"
            >Ticketeer</span
          >
          <span class="hidden truncate text-xs text-muted md:block">{{ title }}</span>
        </span>
      </RouterLink>

      <div class="ml-auto flex min-w-0 items-center gap-2 sm:gap-3">
        <RouterLink
          v-if="auth.isCashier"
          class="hidden min-w-0 items-center gap-2 rounded-app px-2 py-1.5 no-underline hover:bg-canvas sm:flex"
          :to="{ name: 'cashier-profile' }"
        >
          <span
            class="grid h-8 w-8 shrink-0 place-items-center rounded-full bg-secondary-soft text-xs font-bold text-secondary"
            aria-hidden="true"
            >{{ initials || 'К' }}</span
          >
          <span class="max-w-44 truncate text-sm font-semibold text-ink">{{
            auth.user?.fullName
          }}</span>
        </RouterLink>
        <div v-else class="hidden min-w-0 items-center gap-2 sm:flex">
          <span
            class="grid h-8 w-8 shrink-0 place-items-center rounded-full bg-secondary-soft text-xs font-bold text-secondary"
            aria-hidden="true"
            >{{ initials || 'А' }}</span
          >
          <span class="max-w-44 truncate text-sm font-semibold text-ink">{{
            auth.user?.fullName
          }}</span>
        </div>
        <AppButton variant="secondary" class="shrink-0 px-3 sm:px-4" @click="logout">
          <AppIcon name="logout" class="h-5 w-5" />
          <span class="hidden sm:inline">Выйти</span>
          <span class="sr-only sm:hidden">Выйти</span>
        </AppButton>
      </div>
    </div>

    <div v-if="auth.isCashier" class="border-t border-line/70 bg-canvas/60">
      <form
        class="mx-auto grid max-w-[90rem] min-w-0 grid-cols-[7.5rem_minmax(0,1fr)] gap-2 px-4 py-3 sm:grid-cols-[9rem_minmax(0,1fr)_auto] sm:px-6 lg:px-8"
        role="search"
        @submit.prevent="submitSearch"
      >
        <label class="sr-only" for="header-search-kind">Область поиска</label>
        <select id="header-search-kind" v-model="searchKind" class="app-input">
          <option value="questions">Вопросы</option>
          <option value="tickets">Билеты</option>
        </select>
        <label class="sr-only" for="header-search">Поисковый запрос</label>
        <input
          id="header-search"
          v-model="search"
          class="app-input"
          type="search"
          maxlength="200"
          placeholder="Найти вопрос или билет"
        />
        <AppButton type="submit" class="col-span-2 w-full sm:col-span-1 sm:w-auto">
          <AppIcon name="search" class="h-5 w-5" />
          Найти
        </AppButton>
      </form>
    </div>
  </header>
</template>
