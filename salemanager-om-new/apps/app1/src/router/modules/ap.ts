import type { RouteRecordRaw } from 'vue-router'

function Layout() {
  return import('@/layouts/index.vue')
}

const routes: RouteRecordRaw = {
  path: '/ap',
  component: Layout,
  redirect: '/ap/purchase-list/index',
  name: 'ApRouteMenu',
  meta: {
    title: 'AP',
    icon: 'ant-design:shopping-cart-outlined',
    expand: true,
  },
  children: [
    // 采购列表（骨架页面）
    {
      path: '/ap/purchase-list/index',
      name: 'PurchaseListIndex',
      component: () => import('@/views/ap/purchase-list/index.vue'),
      meta: {
        title: '采购列表',
        icon: 'ant-design:unordered-list-outlined',
      },
    },
    // 原料库存（骨架页面）
    {
      path: '/ap/material-stock/index',
      name: 'MaterialStockIndex',
      component: () => import('@/views/ap/material-stock/index.vue'),
      meta: {
        title: '原料库存',
        icon: 'ant-design:database-outlined',
      },
    },
  ],
}

export default routes
