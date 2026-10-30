import type { RouteRecordRaw } from 'vue-router'

const routes: RouteRecordRaw = {
  path: '/customer/info',
  name: 'CustomerInfoIndex',
  component: () => import('@/views/customer/index.vue'),
  meta: {
    title: '客户管理',
    auth: 'CustomerInfo.show',
    authPrefix: 'CustomerInfo',
    icon: 'mdi:account-tie',
  },
}

export default routes
