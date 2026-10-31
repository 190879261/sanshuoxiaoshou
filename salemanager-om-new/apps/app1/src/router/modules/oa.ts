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
    {
      path: '/oa/purchase-request/index',
      name: 'PurchaseRequestOaIndex',
      component: () => import('@/views/purchase/index.vue'),
      meta: {
        title: '采购申请',
        auth: 'PurchaseRequest.show',
        authPrefix: 'PurchaseRequest',
        icon: 'ep:document-add',
      },
    },
    MaterialRoute,
  ],
}
export default routes