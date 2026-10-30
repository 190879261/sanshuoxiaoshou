import type { RouteRecordRaw } from 'vue-router'

const routes: RouteRecordRaw = {
  path: '/material/info',
  name: 'MaterialIndex',
  component: () => import('@/views/material/index.vue'),
  meta: {
    title: '原料管理',
    auth: 'MaterialInfo.show',
    authPrefix: 'MaterialInfo',
    icon: 'ep:box',
  },
}

export default routes
