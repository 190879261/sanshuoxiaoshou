import type { RouteRecordRaw } from 'vue-router'

function Layout() {
  return import('@/layouts/index.vue')
}

const routes: RouteRecordRaw = {
  path: '/sys/logs',
  component: Layout,
  redirect: '/sys/logs/action/index',
  name: 'SysLogsRoute',
  meta: {
    title: '审计日志',
    auth: ['LogLogin.show', 'LogAction.show'],
    icon: 'ant-design:file-search-outlined',
    expand: false,
  },
  children: [
    {
      path: 'login/index',
      name: 'LogLoginMenuIndex',
      component: () => import('@/views/log/login/index.vue'),
      meta: {
        title: '登录日志',
        auth: 'LogLogin.show',
        authPrefix: 'LogLogin',
        icon: 'ant-design:login-outlined',
      },
    },
    {
      path: 'action/index',
      name: 'LogactionMenuIndex',
      component: () => import('@/views/log/action/index.vue'),
      meta: {
        title: '操作日志',
        auth: 'LogAction.show',
        authPrefix: 'LogAction',
        icon: 'ant-design:history-outlined',
      },
    },
  ],
}

export default routes
