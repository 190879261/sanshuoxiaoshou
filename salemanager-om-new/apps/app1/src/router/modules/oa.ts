import type { RouteRecordRaw } from 'vue-router'
import MaterialRoute from './material'

function Layout() {
  return import('@/layouts/index.vue')
}

const routes: RouteRecordRaw = {
  path: '/oa',
  component: Layout,
  redirect: '/oa/purchase-request/index',
  name: 'OaRouteMenu',
  meta: {
    title: 'OA办公',
    icon: 'ant-design:file-text-outlined',
    expand: true,
  },
  children: [
    // 采购申请（骨架页面）
    {
      path: '/oa/purchase-request/index',
      name: 'PurchaseRequestIndex',
      component: () => import('@/views/oa/purchase-request/index.vue'),
      meta: {
        title: '采购申请',
        icon: 'ant-design:form-outlined',
      },
    },
    // 原料管理
    MaterialRoute,
  ],
}

export default routes
