import type { RouteRecordRaw } from 'vue-router'

const routes: RouteRecordRaw = {
  path: '/product/info',
  name: 'ProductInfoIndex',
  component: () => import('@/views/product/index.vue'),
  meta: {
    title: '产品管理',
    auth: 'ProductInfo.show',
    authPrefix: 'ProductInfo',
    icon: 'ep:goods',
  },
}

export default routes
