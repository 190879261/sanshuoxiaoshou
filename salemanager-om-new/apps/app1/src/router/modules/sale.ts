import type { RouteRecordRaw } from 'vue-router'

function Layout() {
  return import('@/layouts/index.vue')
}

const routes: RouteRecordRaw = {
  path: '/sale',
  component: Layout,
  redirect: '/sale/OrderSalePre/index',
  name: 'SaleRouteMenu',
  meta: {
    title: '销售管理',
    auth: ['OrderSalePre.show'],
    icon: 'ep:document-copy',
    expand: true,
  },
  children: [
    // 预销售单
    {
      path: 'OrderSalePre/index',
      name: 'OrderSalePreIndex',
      component: () => import('@/views/sale/order-pre/index.vue'),
      meta: {
        title: '预销售单',
        auth: 'OrderSalePre.show',
        authPrefix: 'OrderSalePre',
        icon: 'mdi:file-document-refresh-outline',
        editPageName: 'OrderSalePreEdit',
        showPageName: 'OrderSalePreShow',
        eventBusName: 'get-data-list',
        keepAlive: ['OrderSalePreEdit', 'OrderSalePreShow'],
      },
    },
    {
      path: 'OrderSalePre/edit/:id',
      name: 'OrderSalePreEdit',
      component: () => import('@/views/sale/order-pre/edit.vue'),
      meta: {
        title: '编辑预销售单',
        auth: ['OrderSalePre.add', 'OrderSalePre.edit'],
        menu: false,
        icon: 'ep:edit-pen',
        activeMenu: '/sale/OrderSalePre/index',
        listPageName: 'OrderSalePreIndex',
        eventBusName: 'get-data-list',
        tabMerge: 'activeMenu',
      },
    },
    {
      path: 'OrderSalePre/show/:id',
      name: 'OrderSalePreShow',
      component: () => import('@/views/sale/order-pre/show.vue'),
      meta: {
        title: '预销售单详情',
        auth: 'OrderSalePre.show',
        menu: false,
        icon: 'ant-design:info-circle-outlined',
        activeMenu: '/sale/OrderSalePre/index',
        editPageName: 'OrderSalePreEdit',
        listPageName: 'OrderSalePreIndex',
        eventBusName: 'get-data-list',
        tabMerge: 'activeMenu',
      },
    },
    // 销售单
    {
      path: 'OrderSale/index',
      name: 'OrderSaleIndex',
      component: () => import('@/views/sale/order/index.vue'),
      meta: {
        title: '销售单',
        auth: 'OrderSale.show',
        authPrefix: 'OrderSale',
        icon: 'mdi:file-document-check-outline',
        editPageName: 'OrderSalePreEdit',
        showPageName: 'OrderSaleShow',
        eventBusName: 'get-data-list',
        keepAlive: ['OrderSaleEdit', 'OrderSaleShow'],
      },
    },
    {
      path: 'OrderSale/edit/:id',
      name: 'OrderSaleEdit',
      component: () => import('@/views/sale/order-pre/edit.vue'),
      meta: {
        title: '编辑销售单',
        auth: ['OrderSale.add', 'OrderSale.edit'],
        menu: false,
        icon: 'ep:edit-pen',
        activeMenu: '/sale/OrderSale/index',
        listPageName: 'OrderSaleIndex',
        eventBusName: 'get-data-list',
        tabMerge: 'activeMenu',
      },
    },
    {
      path: 'OrderSale/show/:id',
      name: 'OrderSaleShow',
      component: () => import('@/views/sale/order/show.vue'),
      meta: {
        title: '销售单详情',
        auth: 'OrderSale.show',
        menu: false,
        icon: 'ant-design:info-circle-outlined',
        activeMenu: '/sale/OrderSale/index',
        editPageName: 'OrderSaleEdit',
        listPageName: 'OrderSaleIndex',
        eventBusName: 'get-data-list',
        tabMerge: 'activeMenu',
      },
    },
  ],
}

export default routes
