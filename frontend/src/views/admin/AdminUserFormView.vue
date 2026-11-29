<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { usersApi, groupsApi } from '@/api/admin'
import { ApiError } from '@/api/http'
import type { GroupResponse } from '@/types/admin'
import AppAlert from '@/components/AppAlert.vue'
import AppButton from '@/components/AppButton.vue'
const route = useRoute(),
  router = useRouter(),
  id = computed(() =>
    route.params.id && route.params.id !== 'new' ? Number(route.params.id) : null,
  ),
  groups = ref<GroupResponse[]>([]),
  login = ref(''),
  fullName = ref(''),
  password = ref(''),
  password2 = ref(''),
  groupId = ref<number | null>(null),
  isActive = ref(true),
  reset = ref(''),
  reset2 = ref(''),
  saving = ref(false),
  error = ref(''),
  message = ref('')
const editing = computed(() => id.value !== null)
async function load() {
  try {
    groups.value = await groupsApi.list()
    if (id.value) {
      const u = await usersApi.get(id.value)
      login.value = u.login
      fullName.value = u.fullName
      groupId.value = u.groupId
      isActive.value = u.isActive
    }
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось загрузить данные.'
  }
}
async function save() {
  if (
    !login.value.trim() ||
    !fullName.value.trim() ||
    (editing.value ? false : password.value.length < 8)
  ) {
    error.value = 'Заполните обязательные поля (пароль — минимум 8 символов).'
    return
  }
  if (!editing.value && password.value !== password2.value) {
    error.value = 'Пароли не совпадают.'
    return
  }
  saving.value = true
  error.value = ''
  try {
    if (id.value)
      await usersApi.update(id.value, {
        login: login.value.trim(),
        fullName: fullName.value.trim(),
        groupId: groupId.value,
        isActive: isActive.value,
      })
    else
      await usersApi.create({
        login: login.value.trim(),
        fullName: fullName.value.trim(),
        password: password.value,
        groupId: groupId.value,
      })
    await router.push({ name: 'admin-users' })
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось сохранить пользователя.'
  } finally {
    saving.value = false
  }
}
async function resetPassword() {
  if (!id.value || reset.value.length < 8 || reset.value !== reset2.value) {
    error.value = 'Новый пароль должен быть не короче 8 символов и совпадать с подтверждением.'
    return
  }
  try {
    await usersApi.resetPassword(id.value, { password: reset.value })
    reset.value = ''
    reset2.value = ''
    message.value = 'Пароль сброшен.'
  } catch (e) {
    error.value = e instanceof ApiError ? e.message : 'Не удалось сбросить пароль.'
  }
}
onMounted(load)
</script>
<template>
  <section class="max-w-3xl space-y-5">
    <h1 class="text-3xl font-bold">
      {{ editing ? 'Редактирование пользователя' : 'Новый кассир' }}
    </h1>
    <AppAlert v-if="error" tone="danger">{{ error }}</AppAlert
    ><AppAlert v-if="message" tone="success">{{ message }}</AppAlert>
    <form class="space-y-4 rounded-app border border-line bg-surface p-5" @submit.prevent="save">
      <label class="block text-sm font-semibold"
        >Логин<input v-model="login" maxlength="100" class="app-input mt-1" required /></label
      ><label class="block text-sm font-semibold"
        >ФИО<input v-model="fullName" maxlength="200" class="app-input mt-1" required /></label
      ><template v-if="!editing"
        ><label class="block text-sm font-semibold"
          >Пароль<input
            v-model="password"
            type="password"
            minlength="8"
            class="app-input mt-1"
            required /></label
        ><label class="block text-sm font-semibold"
          >Подтверждение пароля<input
            v-model="password2"
            type="password"
            class="app-input mt-1"
            required /></label></template
      ><label class="block text-sm font-semibold"
        >Группа<select v-model="groupId" class="app-input mt-1">
          <option :value="null">Группа не назначена</option>
          <option v-for="g in groups" :key="g.id" :value="g.id">{{ g.name }}</option>
        </select></label
      ><label v-if="editing" class="flex items-center gap-2 text-sm font-semibold"
        ><input v-model="isActive" type="checkbox" /> Учётная запись активна</label
      >
      <div class="flex gap-3">
        <AppButton type="submit" :loading="saving">Сохранить</AppButton
        ><RouterLink class="app-button-secondary" :to="{ name: 'admin-users' }">Отмена</RouterLink>
      </div>
    </form>
    <form
      v-if="editing"
      class="space-y-3 rounded-app border border-line bg-surface p-5"
      @submit.prevent="resetPassword"
    >
      <h2 class="text-lg font-semibold">Сброс пароля</h2>
      <p class="text-sm text-muted">Старый пароль не отображается и не сохраняется.</p>
      <input
        v-model="reset"
        type="password"
        minlength="8"
        class="app-input"
        placeholder="Новый пароль"
      /><input
        v-model="reset2"
        type="password"
        class="app-input"
        placeholder="Подтверждение"
      /><AppButton type="submit">Сбросить пароль</AppButton>
    </form>
  </section>
</template>
