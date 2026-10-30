import type { RouteRecordRaw } from 'vue-router'

const routes: RouteRecordRaw = {
  path: '/supplier/info',
  name: 'SupplierInfoIndex',
  component: () => import('@/views/supplier/index.vue'),
  meta: {
    title: '供应商管理',
    auth: 'SupplierInfo.show',
    authPrefix: 'SupplierInfo',
    icon: 'ep:office-building',
  },
}

export default routes
