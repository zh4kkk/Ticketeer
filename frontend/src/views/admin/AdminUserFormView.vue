<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { groupsApi, usersApi } from '@/api/admin'
import { ApiAbortError, ApiError } from '@/api/http'
import { getSessionGeneration } from '@/api/session'
import AppAlert from '@/components/AppAlert.vue'
import AppButton from '@/components/AppButton.vue'
import ErrorState from '@/components/ErrorState.vue'
import LoadingState from '@/components/LoadingState.vue'
import type { GroupResponse } from '@/types/admin'
import { isUncertainMutationError } from '@/utils/attempts'
import { parsePositiveInt } from '@/utils/routeQuery'

const route = useRoute()
const router = useRouter()
const editing = computed(() => route.name === 'admin-user-edit')
const id = computed(() => (editing.value ? parsePositiveInt(route.params.id) : undefined))
const groups = ref<GroupResponse[]>([])
const login = ref('')
const fullName = ref('')
const password = ref('')
const password2 = ref('')
const groupId = ref<number | null>(null)
const isActive = ref(true)
const initialActive = ref(true)
const resetPasswordValue = ref('')
const resetPasswordConfirmation = ref('')
const loading = ref(false)
const loaded = ref(false)
const saving = ref(false)
const resetting = ref(false)
const error = ref('')
const resetError = ref('')
const message = ref('')
let controller: AbortController | null = null
let lifecycle = 0
let loadRequest = 0
let destroyed = false

function current(operation: number, session: number): boolean {
  return !destroyed && operation === lifecycle && session === getSessionGeneration()
}

function passwordError(value: string): string {
  if (value.length < 8) return 'Пароль должен содержать минимум 8 символов.'
  if (new TextEncoder().encode(value).byteLength > 72)
    return 'Пароль не должен превышать 72 байта UTF-8.'
  return ''
}

function resetState(): void {
  controller?.abort()
  lifecycle += 1
  loadRequest += 1
  groups.value = []
  login.value = ''
  fullName.value = ''
  password.value = ''
  password2.value = ''
  groupId.value = null
  isActive.value = true
  initialActive.value = true
  resetPasswordValue.value = ''
  resetPasswordConfirmation.value = ''
  loading.value = false
  loaded.value = false
  saving.value = false
  resetting.value = false
  error.value = ''
  resetError.value = ''
  message.value = ''
}

async function load(): Promise<void> {
  controller?.abort()
  const operation = lifecycle
  const requestId = ++loadRequest
  const session = getSessionGeneration()
  const currentId = id.value
  if (editing.value && currentId === undefined) {
    error.value = 'Некорректный идентификатор пользователя.'
    return
  }
  const request = new AbortController()
  controller = request
  loading.value = true
  loaded.value = false
  error.value = ''
  try {
    const [groupList, user] = await Promise.all([
      groupsApi.list(request.signal),
      editing.value ? usersApi.get(currentId as number, request.signal) : Promise.resolve(null),
    ])
    if (!current(operation, session) || requestId !== loadRequest) return
    groups.value = groupList
    if (user) {
      login.value = user.login
      fullName.value = user.fullName
      groupId.value = user.groupId
      isActive.value = user.isActive
      initialActive.value = user.isActive
    }
    loaded.value = true
  } catch (cause) {
    if (cause instanceof ApiAbortError || !current(operation, session) || requestId !== loadRequest)
      return
    error.value =
      cause instanceof ApiError && cause.status === 404
        ? 'Кассир не найден.'
        : cause instanceof ApiError
          ? cause.message
          : 'Не удалось загрузить данные пользователя.'
  } finally {
    if (current(operation, session) && requestId === loadRequest) loading.value = false
  }
}

async function save(): Promise<void> {
  if (saving.value || resetting.value || loading.value || !loaded.value) return
  const currentId = id.value
  if (editing.value && currentId === undefined) return
  const normalizedLogin = login.value.trim()
  const normalizedName = fullName.value.trim()
  if (!normalizedLogin || !normalizedName) {
    error.value = 'Логин и ФИО обязательны.'
    return
  }
  if (normalizedLogin.length > 100 || normalizedName.length > 200) {
    error.value = 'Логин должен быть не длиннее 100 символов, ФИО — не длиннее 200.'
    return
  }
  if (!editing.value) {
    const validation = passwordError(password.value)
    if (validation) {
      error.value = validation
      return
    }
    if (password.value !== password2.value) {
      error.value = 'Пароли не совпадают.'
      return
    }
  }
  if (
    editing.value &&
    initialActive.value &&
    !isActive.value &&
    !confirm(
      'Деактивировать учётную запись кассира? Его действующие JWT перестанут приниматься backend.',
    )
  ) {
    isActive.value = true
    return
  }
  const operation = lifecycle
  const session = getSessionGeneration()
  const createBody = Object.freeze({
    login: normalizedLogin,
    fullName: normalizedName,
    password: password.value,
    groupId: groupId.value,
  })
  const updateBody = Object.freeze({
    login: normalizedLogin,
    fullName: normalizedName,
    groupId: groupId.value,
    isActive: isActive.value,
  })
  saving.value = true
  error.value = ''
  message.value = ''
  try {
    if (editing.value) await usersApi.update(currentId as number, updateBody)
    else await usersApi.create(createBody)
    if (!current(operation, session)) return
    await router.push({ name: 'admin-users' })
  } catch (cause) {
    if (!current(operation, session)) return
    error.value = isUncertainMutationError(cause)
      ? 'Результат сохранения неизвестен. Откройте список кассиров и проверьте актуальные данные перед повтором.'
      : cause instanceof ApiError
        ? cause.message
        : 'Не удалось сохранить пользователя.'
  } finally {
    if (current(operation, session)) saving.value = false
  }
}

async function resetUserPassword(): Promise<void> {
  if (
    resetting.value ||
    saving.value ||
    loading.value ||
    !loaded.value ||
    !editing.value ||
    id.value === undefined
  )
    return
  const validation = passwordError(resetPasswordValue.value)
  if (validation) {
    resetError.value = validation
    return
  }
  if (resetPasswordValue.value !== resetPasswordConfirmation.value) {
    resetError.value = 'Новый пароль и подтверждение не совпадают.'
    return
  }
  const operation = lifecycle
  const session = getSessionGeneration()
  const currentId = id.value
  const body = Object.freeze({ password: resetPasswordValue.value })
  resetting.value = true
  resetError.value = ''
  error.value = ''
  message.value = ''
  try {
    await usersApi.resetPassword(currentId, body)
    if (!current(operation, session)) return
    resetPasswordValue.value = ''
    resetPasswordConfirmation.value = ''
    message.value =
      'Пароль успешно изменён. Backend не завершает уже выданные JWT-сессии автоматически.'
  } catch (cause) {
    if (!current(operation, session)) return
    resetError.value = isUncertainMutationError(cause)
      ? 'Результат сброса пароля неизвестен. Не отправляйте запрос повторно автоматически; проверьте вход новым паролем.'
      : cause instanceof ApiError
        ? cause.message
        : 'Не удалось сбросить пароль.'
  } finally {
    if (current(operation, session)) resetting.value = false
  }
}

watch(
  () => `${String(route.name)}:${String(route.params.id ?? '')}`,
  () => {
    resetState()
    void load()
  },
  { immediate: true },
)
onBeforeUnmount(() => {
  destroyed = true
  lifecycle += 1
  loadRequest += 1
  controller?.abort()
  password.value = ''
  password2.value = ''
  resetPasswordValue.value = ''
  resetPasswordConfirmation.value = ''
})
</script>

<template>
  <section class="max-w-3xl space-y-5">
    <h1 class="text-3xl font-bold">{{ editing ? 'Редактирование кассира' : 'Новый кассир' }}</h1>
    <LoadingState v-if="loading" />
    <ErrorState v-else-if="error && !loaded" :message="error" :retry="load" />
    <template v-else-if="loaded">
      <AppAlert v-if="error">{{ error }}</AppAlert>
      <AppAlert v-if="message" variant="success">{{ message }}</AppAlert>
      <form class="space-y-4 rounded-app border border-line bg-surface p-5" @submit.prevent="save">
        <label class="block text-sm font-semibold"
          >Логин<input
            v-model="login"
            maxlength="100"
            class="app-input mt-1"
            :disabled="saving || resetting"
            required
        /></label>
        <label class="block text-sm font-semibold"
          >ФИО<input
            v-model="fullName"
            maxlength="200"
            class="app-input mt-1"
            :disabled="saving || resetting"
            required
        /></label>
        <template v-if="!editing">
          <label class="block text-sm font-semibold"
            >Пароль<input
              v-model="password"
              type="password"
              minlength="8"
              class="app-input mt-1"
              :disabled="saving"
              required
          /></label>
          <label class="block text-sm font-semibold"
            >Подтверждение пароля<input
              v-model="password2"
              type="password"
              class="app-input mt-1"
              :disabled="saving"
              required
          /></label>
          <p class="text-sm text-muted">Минимум 8 символов, максимум 72 байта UTF-8.</p>
        </template>
        <label class="block text-sm font-semibold"
          >Группа<select v-model="groupId" class="app-input mt-1" :disabled="saving || resetting">
            <option :value="null">Группа не назначена</option>
            <option v-for="group in groups" :key="group.id" :value="group.id">
              {{ group.name }}
            </option>
          </select></label
        >
        <label v-if="editing" class="flex items-center gap-2 text-sm font-semibold"
          ><input v-model="isActive" type="checkbox" :disabled="saving || resetting" /> Учётная
          запись активна</label
        >
        <div class="flex gap-3">
          <AppButton type="submit" :loading="saving" :disabled="resetting">Сохранить</AppButton
          ><RouterLink class="app-button-secondary" :to="{ name: 'admin-users' }"
            >Отмена</RouterLink
          >
        </div>
      </form>
      <form
        v-if="editing"
        class="space-y-3 rounded-app border border-line bg-surface p-5"
        @submit.prevent="resetUserPassword"
      >
        <h2 class="text-lg font-semibold">Сброс пароля</h2>
        <p class="text-sm text-muted">
          Старый пароль не отображается. Новый пароль: 8+ символов и не более 72 байт UTF-8.
        </p>
        <AppAlert v-if="resetError">{{ resetError }}</AppAlert>
        <input
          v-model="resetPasswordValue"
          type="password"
          minlength="8"
          class="app-input"
          aria-label="Новый пароль"
          placeholder="Новый пароль"
          :disabled="saving || resetting"
          required
        />
        <input
          v-model="resetPasswordConfirmation"
          type="password"
          class="app-input"
          aria-label="Подтверждение нового пароля"
          placeholder="Подтверждение"
          :disabled="saving || resetting"
          required
        />
        <AppButton type="submit" :loading="resetting" :disabled="saving">Сбросить пароль</AppButton>
      </form>
    </template>
  </section>
</template>
