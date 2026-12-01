import { createRouter, createWebHistory, type RouteMeta } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import AdminLayout from '@/layouts/AdminLayout.vue'
import CashierLayout from '@/layouts/CashierLayout.vue'
import AdminHomeView from '@/views/AdminHomeView.vue'
import CashierHomeView from '@/views/CashierHomeView.vue'
import LoginView from '@/views/LoginView.vue'
import StatusView from '@/views/StatusView.vue'
import RootView from '@/views/RootView.vue'
import CashierTopicsView from '@/views/cashier/CashierTopicsView.vue'
import CashierTicketsView from '@/views/cashier/CashierTicketsView.vue'
import CashierTicketDetailView from '@/views/cashier/CashierTicketDetailView.vue'
import CashierExamsView from '@/views/cashier/CashierExamsView.vue'
import CashierExamDetailView from '@/views/cashier/CashierExamDetailView.vue'
import CashierQuestionsView from '@/views/cashier/CashierQuestionsView.vue'
import CashierQuestionDetailView from '@/views/cashier/CashierQuestionDetailView.vue'
import CashierRandomTrainingView from '@/views/cashier/CashierRandomTrainingView.vue'
import CashierAttemptView from '@/views/cashier/CashierAttemptView.vue'
import CashierAttemptResultView from '@/views/cashier/CashierAttemptResultView.vue'
import CashierProfileView from '@/views/cashier/CashierProfileView.vue'
import CashierHistoryView from '@/views/cashier/CashierHistoryView.vue'
import CashierStatisticsView from '@/views/cashier/CashierStatisticsView.vue'
import AdminUsersView from '@/views/admin/AdminUsersView.vue'
import AdminUserFormView from '@/views/admin/AdminUserFormView.vue'
import AdminSimpleCrudView from '@/views/admin/AdminSimpleCrudView.vue'
import AdminQuestionsView from '@/views/admin/AdminQuestionsView.vue'
import AdminQuestionFormView from '@/views/admin/AdminQuestionFormView.vue'
import AdminMaterialsView from '@/views/admin/AdminMaterialsView.vue'
import AdminStatisticsView from '@/views/admin/AdminStatisticsView.vue'
import AdminUserStatisticsView from '@/views/admin/AdminUserStatisticsView.vue'
import AdminUserAttemptsView from '@/views/admin/AdminUserAttemptsView.vue'
import AdminAttemptDetailView from '@/views/admin/AdminAttemptDetailView.vue'
import AdminGroupStatisticsView from '@/views/admin/AdminGroupStatisticsView.vue'

declare module 'vue-router' {
  interface RouteMeta {
    requiresAuth?: boolean
    roles?: Array<'Admin' | 'Cashier'>
    adminEntity?: 'groups' | 'topics' | 'tickets' | 'exams'
    pageMode?: 'list' | 'create' | 'edit'
  }
}

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/', name: 'root', component: RootView },
    { path: '/login', name: 'login', component: LoginView },
    {
      path: '/cashier',
      component: CashierLayout,
      meta: { requiresAuth: true, roles: ['Cashier'] } satisfies RouteMeta,
      children: [
        { path: '', name: 'cashier-home', component: CashierHomeView },
        { path: 'profile', name: 'cashier-profile', component: CashierProfileView },
        { path: 'history', name: 'cashier-history', component: CashierHistoryView },
        { path: 'statistics', name: 'cashier-statistics', component: CashierStatisticsView },
        { path: 'topics', name: 'cashier-topics', component: CashierTopicsView },
        { path: 'tickets', name: 'cashier-tickets', component: CashierTicketsView },
        { path: 'tickets/:id', name: 'cashier-ticket-detail', component: CashierTicketDetailView },
        { path: 'exams', name: 'cashier-exams', component: CashierExamsView },
        { path: 'exams/:id', name: 'cashier-exam-detail', component: CashierExamDetailView },
        { path: 'questions', name: 'cashier-questions', component: CashierQuestionsView },
        {
          path: 'questions/:id',
          name: 'cashier-question-detail',
          component: CashierQuestionDetailView,
        },
        {
          path: 'training/random',
          name: 'cashier-random-training',
          component: CashierRandomTrainingView,
        },
        { path: 'attempts/:id', name: 'cashier-attempt', component: CashierAttemptView },
        {
          path: 'attempts/:id/result',
          name: 'cashier-attempt-result',
          component: CashierAttemptResultView,
        },
      ],
    },
    {
      path: '/admin',
      component: AdminLayout,
      meta: { requiresAuth: true, roles: ['Admin'] } satisfies RouteMeta,
      children: [
        { path: '', name: 'admin-home', component: AdminHomeView },
        { path: 'users', name: 'admin-users', component: AdminUsersView },
        { path: 'users/new', name: 'admin-user-new', component: AdminUserFormView },
        { path: 'users/:id', name: 'admin-user-edit', component: AdminUserFormView },
        {
          path: 'groups',
          name: 'admin-groups',
          component: AdminSimpleCrudView,
          meta: { adminEntity: 'groups', pageMode: 'list' },
        },
        {
          path: 'groups/new',
          name: 'admin-group-new',
          component: AdminSimpleCrudView,
          meta: { adminEntity: 'groups', pageMode: 'create' },
        },
        {
          path: 'groups/:id',
          name: 'admin-group-edit',
          component: AdminSimpleCrudView,
          meta: { adminEntity: 'groups', pageMode: 'edit' },
        },
        {
          path: 'topics',
          name: 'admin-topics',
          component: AdminSimpleCrudView,
          meta: { adminEntity: 'topics', pageMode: 'list' },
        },
        {
          path: 'topics/new',
          name: 'admin-topic-new',
          component: AdminSimpleCrudView,
          meta: { adminEntity: 'topics', pageMode: 'create' },
        },
        {
          path: 'topics/:id',
          name: 'admin-topic-edit',
          component: AdminSimpleCrudView,
          meta: { adminEntity: 'topics', pageMode: 'edit' },
        },
        { path: 'questions', name: 'admin-questions', component: AdminQuestionsView },
        { path: 'questions/new', name: 'admin-question-new', component: AdminQuestionFormView },
        { path: 'questions/:id', name: 'admin-question-edit', component: AdminQuestionFormView },
        {
          path: 'tickets',
          name: 'admin-tickets',
          component: AdminMaterialsView,
          meta: { adminEntity: 'tickets', pageMode: 'list' },
        },
        {
          path: 'tickets/new',
          name: 'admin-ticket-new',
          component: AdminMaterialsView,
          meta: { adminEntity: 'tickets', pageMode: 'create' },
        },
        {
          path: 'tickets/:id',
          name: 'admin-ticket-edit',
          component: AdminMaterialsView,
          meta: { adminEntity: 'tickets', pageMode: 'edit' },
        },
        {
          path: 'exams',
          name: 'admin-exams',
          component: AdminMaterialsView,
          meta: { adminEntity: 'exams', pageMode: 'list' },
        },
        {
          path: 'exams/new',
          name: 'admin-exam-new',
          component: AdminMaterialsView,
          meta: { adminEntity: 'exams', pageMode: 'create' },
        },
        {
          path: 'exams/:id',
          name: 'admin-exam-edit',
          component: AdminMaterialsView,
          meta: { adminEntity: 'exams', pageMode: 'edit' },
        },
        { path: 'statistics', name: 'admin-statistics', component: AdminStatisticsView },
        {
          path: 'statistics/users/:id',
          name: 'admin-user-statistics',
          component: AdminUserStatisticsView,
        },
        {
          path: 'statistics/users/:id/attempts',
          name: 'admin-user-attempts',
          component: AdminUserAttemptsView,
        },
        {
          path: 'statistics/users/:userId/attempts/:attemptId',
          name: 'admin-attempt-detail',
          component: AdminAttemptDetailView,
        },
        {
          path: 'statistics/groups/:id',
          name: 'admin-group-statistics',
          component: AdminGroupStatisticsView,
        },
      ],
    },
    { path: '/403', name: 'forbidden', component: StatusView, props: { code: 403 } },
    { path: '/:pathMatch(.*)*', name: 'not-found', component: StatusView, props: { code: 404 } },
  ],
})

router.beforeEach(async (to) => {
  const auth = useAuthStore()
  await auth.initializeSession()
  auth.ensureSessionActive()
  if (to.name === 'root') {
    return auth.isAdmin
      ? { name: 'admin-home' }
      : auth.isCashier
        ? { name: 'cashier-home' }
        : { name: 'login' }
  }
  if (to.meta.requiresAuth && !auth.isAuthenticated) {
    return {
      name: 'login',
      query: {
        redirect: to.fullPath,
        ...(auth.sessionEndReason ? { reason: auth.sessionEndReason } : {}),
      },
    }
  }
  if (to.name === 'login' && auth.isAuthenticated) {
    return auth.isAdmin ? { name: 'admin-home' } : { name: 'cashier-home' }
  }
  const roles = to.meta.roles
  if (roles && auth.user && !roles.includes(auth.user.role)) return { name: 'forbidden' }
  return true
})

export default router
