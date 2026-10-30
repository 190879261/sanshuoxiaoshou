import type { RouteRecordRaw } from 'vue-router'

const routes: RouteRecordRaw = {
  path: '/',
  name: 'HomeRouteIndex',
  component: () => import('@/views/index.vue'),
  meta: {
    title: '首页',
    singleMenu: true,
    icon: 'ant-design:home-outlined',
  },
}

export default routes
