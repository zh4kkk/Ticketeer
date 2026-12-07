<script setup lang="ts">
import { computed, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ApiError } from '@/api/http'
import AppAlert from '@/components/AppAlert.vue'
import AppButton from '@/components/AppButton.vue'
import { AuthProfileError, useAuthStore } from '@/stores/auth'

const auth = useAuthStore()
const router = useRouter()
const route = useRoute()
const login = ref('')
const password = ref('')
const isSubmitting = ref(false)
const errorMessage = ref('')
const isRetryingSession = ref(false)

const canSubmit = computed(() => login.value.trim().length > 0 && password.value.length > 0)

function messageFor(error: unknown): string {
  if (error instanceof AuthProfileError) return error.message
  if (error instanceof ApiError) {
    if (error.status === 401) return 'Неверный логин или пароль.'
    if (error.status === 0) return error.message
    return error.message
  }
  if (error instanceof Error) return error.message
  return 'Не удалось выполнить вход. Попробуйте ещё раз.'
}

function safeRedirect(): string {
  const redirect = typeof route.query.redirect === 'string' ? route.query.redirect : ''
  const home = auth.isAdmin ? '/admin' : '/cashier'
  if (!redirect || redirect.startsWith('//') || /^[a-z][a-z\d+.-]*:/i.test(redirect)) return home
  let resolved
  try {
    resolved = router.resolve(redirect)
  } catch {
    return home
  }
  const roles = resolved.meta.roles
  const isAllowed =
    resolved.meta.requiresAuth === true &&
    resolved.name !== 'login' &&
    resolved.name !== 'not-found' &&
    Boolean(auth.user && roles?.includes(auth.user.role))
  return isAllowed ? resolved.fullPath : home
}

async function retrySession(): Promise<void> {
  if (isSubmitting.value || isRetryingSession.value) return
  isRetryingSession.value = true
  errorMessage.value = ''
  try {
    await auth.retrySession()
    if (auth.isAuthenticated) await router.replace(safeRedirect())
  } catch (error) {
    errorMessage.value = messageFor(error)
  } finally {
    isRetryingSession.value = false
  }
}

async function submit(): Promise<void> {
  if (!canSubmit.value || isSubmitting.value || isRetryingSession.value) return
  isSubmitting.value = true
  errorMessage.value = ''
  try {
    await auth.login({ login: login.value.trim(), password: password.value })
    await router.replace(safeRedirect())
  } catch (error) {
    errorMessage.value = messageFor(error)
  } finally {
    isSubmitting.value = false
  }
}
</script>

<template>
  <main class="min-h-screen bg-canvas p-3 sm:grid sm:place-items-center sm:p-6">
    <section
      class="mx-auto grid min-h-[calc(100vh-1.5rem)] w-full max-w-5xl overflow-hidden rounded-[1.25rem] border border-line bg-surface shadow-xl sm:min-h-0 lg:grid-cols-[1.05fr_0.95fr]"
    >
      <div
        class="relative hidden overflow-hidden bg-graphite p-10 text-white lg:flex lg:min-h-[38rem] lg:flex-col lg:justify-between"
      >
        <div
          class="absolute -right-24 -top-24 h-80 w-80 rounded-full border-[4rem] border-white/5"
          aria-hidden="true"
        />
        <div class="relative flex items-center gap-3">
          <span class="grid h-11 w-11 place-items-center rounded-app bg-brand text-xl font-black"
            >T</span
          >
          <span class="text-xl font-extrabold tracking-tight">Ticketeer</span>
        </div>
        <div class="relative max-w-md">
          <p class="text-sm font-bold uppercase tracking-[0.16em] text-white/65">
            Корпоративное обучение
          </p>
          <h1 class="mt-4 text-4xl font-bold leading-tight">
            Знания, необходимые для уверенной работы
          </h1>
          <p class="mt-5 leading-7 text-white/75">
            Учебные материалы, тренировки и проверка профессиональных знаний билетных кассиров в
            одном пространстве.
          </p>
        </div>
        <p class="relative text-sm text-white/55">Защищённый доступ для сотрудников</p>
      </div>

      <div class="flex items-center px-5 py-10 sm:px-10 lg:px-14">
        <div class="mx-auto w-full max-w-sm">
          <div class="mb-8">
            <div class="mb-7 flex items-center gap-3 lg:hidden">
              <span
                class="grid h-10 w-10 place-items-center rounded-app bg-brand text-lg font-black text-white"
                >T</span
              >
              <span class="text-xl font-extrabold tracking-tight text-ink">Ticketeer</span>
            </div>
            <p class="page-eyebrow">Добро пожаловать</p>
            <h1 class="page-title">Вход в приложение</h1>
            <p class="page-description">Используйте выданные администратором логин и пароль.</p>
          </div>
          <AppAlert
            v-if="route.query.reason === 'expired'"
            message="Срок действия сессии истёк. Войдите снова."
            variant="info"
            class="mb-4"
          />
          <AppAlert
            v-else-if="route.query.reason === 'unauthorized'"
            message="Сессия больше недействительна. Войдите снова."
            variant="info"
            class="mb-4"
          />
          <div v-if="auth.initializationError" class="mb-4 space-y-3">
            <AppAlert :message="auth.initializationError" variant="info" />
            <AppButton
              variant="secondary"
              :loading="isRetryingSession"
              :disabled="isSubmitting || isRetryingSession"
              @click="retrySession"
              >Повторить проверку</AppButton
            >
          </div>
          <AppAlert v-if="errorMessage" :message="errorMessage" class="mb-4" />
          <form class="space-y-5" @submit.prevent="submit">
            <div>
              <label for="login" class="mb-1.5 block text-sm font-semibold text-ink">Логин</label>
              <input
                id="login"
                v-model="login"
                name="login"
                type="text"
                autocomplete="username"
                maxlength="100"
                required
                class="app-input"
                :disabled="isSubmitting || isRetryingSession"
              />
            </div>
            <div>
              <label for="password" class="mb-1.5 block text-sm font-semibold text-ink"
                >Пароль</label
              >
              <input
                id="password"
                v-model="password"
                name="password"
                type="password"
                autocomplete="current-password"
                required
                class="app-input"
                :disabled="isSubmitting || isRetryingSession"
              />
            </div>
            <AppButton
              type="submit"
              :loading="isSubmitting"
              :disabled="!canSubmit || isRetryingSession"
              class="w-full"
              >Войти</AppButton
            >
          </form>
        </div>
      </div>
    </section>
  </main>
</template>
