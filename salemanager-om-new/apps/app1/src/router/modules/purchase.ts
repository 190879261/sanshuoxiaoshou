import type { RouteRecordRaw } from 'vue-router'

const routes: RouteRecordRaw = {
  path: '/purchase/request',
  name: 'PurchaseRequestIndex',
  component: () => import('@/views/purchase/index.vue'),
  meta: {
    title: '采购申请',
    auth: 'PurchaseRequest.show',
    authPrefix: 'PurchaseRequest',
    icon: 'ep:document-add',
  },
}

export default routes
