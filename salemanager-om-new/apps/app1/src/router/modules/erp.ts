import type { RouteRecordRaw } from 'vue-router'
import CustomerRoute from './customer'
import ProductRoute from './product'
import SaleRoute from './sale'
import SupplierRoute from './supplier'

function Layout() {
  return import('@/layouts/index.vue')
}

const routes: RouteRecordRaw = {
  path: '/erp',
  component: Layout,
  redirect: '/customer/info',
  name: 'ErpRouteMenu',
  meta: {
    title: 'ERP',
    icon: 'ant-design:appstore-outlined',
    expand: true,
  },
  children: [
    CustomerRoute,
    SupplierRoute,
    ProductRoute,
    SaleRoute,
  ],
}

export default routes
