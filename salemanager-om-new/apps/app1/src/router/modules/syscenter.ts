import type { RouteRecordRaw } from 'vue-router'
import SysRoute from './sys'
import SysLogRoute from './sys.logs'

function Layout() {
  return import('@/layouts/index.vue')
}

const routes: RouteRecordRaw = {
  path: '/sys-center',
  component: Layout,
  redirect: '/sys/user/index',
  name: 'SysCenterRouteMenu',
  meta: {
    title: '系统中心',
    icon: 'ant-design:control-outlined',
    expand: true,
  },
  children: [
    SysRoute,
    SysLogRoute,
  ],
}

export default routes
