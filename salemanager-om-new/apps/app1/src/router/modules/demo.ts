import type { RouteRecordRaw } from 'vue-router'

function Layout() {
  return import('@/layouts/index.vue')
}

const routes: RouteRecordRaw = {
  path: '/demo',
  component: Layout,
  redirect: '/demo/contract/index',
  name: 'DemoRouteMenu',
  meta: {
    title: '演示',
    auth: ['Contract.show', 'Tree.show'],
    icon: 'i-ri:function-line',
    expand: false,
  },
  children: [
    // 综合演示
    {
      path: 'contract/index',
      name: 'ContractIndex',
      component: () => import('@/views/demo/basic/index.vue'),
      meta: {
        title: '综合示例',
        auth: 'Contract.show',
        authPrefix: 'Contract',
        icon: 'ep:document',
        editPageName: 'ContractEdit',
        showPageName: 'ContractShow',
        eventBusName: 'get-data-list',
        keepAlive: ['ContractEdit', 'ContractShow'],
      },
    },
    {
      path: 'contract/edit/:id',
      name: 'ContractEdit',
      component: () => import('@/views/demo/basic/edit.vue'),
      meta: {
        title: '编辑',
        auth: ['Contract.add', 'Contract.edit'],
        menu: false,
        icon: 'ep:edit-pen',
        activeMenu: '/demo/contract/index',
        listPageName: 'ContractIndex',
        eventBusName: 'get-data-list',
        tabMerge: 'activeMenu',
      },
    },
    {
      path: 'contract/show/:id',
      name: 'ContractShow',
      component: () => import('@/views/demo/basic/show.vue'),
      meta: {
        title: '详情',
        auth: 'Contract.show',
        menu: false,
        icon: 'ant-design:info-circle-outlined',
        activeMenu: '/demo/contract/index',
        editPageName: 'ContractEdit',
        listPageName: 'ContractIndex',
        eventBusName: 'get-data-list',
        tabMerge: 'activeMenu',
      },
    },
    // 简单页面
    {
      path: 'simple/index',
      name: 'SimpleIndex',
      component: () => import('@/views/demo/simple/index.vue'),
      meta: {
        title: '简单页面',
        auth: 'SimpleSimple.show',
        authPrefix: 'SimpleSimple',
        icon: 'ep:document',
      },
    },
    // 简单页面-左侧树
    {
      path: 'simple-tree/index',
      name: 'SimpleTreeIndex',
      component: () => import('@/views/demo/simple-tree/index.vue'),
      meta: {
        title: '客户管理',
        auth: 'SimpleSimple.show',
        authPrefix: 'SimpleSimple',
        icon: 'ep:document',
      },
    },
    // 树型列表
    {
      path: 'tree/index',
      name: 'DemoTreeIndex',
      component: () => import('@/views/demo/tree/index.vue'),
      meta: {
        title: '材料类别',
        auth: 'Tree.show',
        authPrefix: 'Tree',
        icon: 'ri:node-tree',
      },
    },
  ],
}

export default routes
