import type { RouteRecordRaw } from 'vue-router'

function Layout() {
  return import('@/layouts/index.vue')
}

const routes: RouteRecordRaw = {
  path: '/sys',
  component: Layout,
  redirect: '/sys/user/index',
  name: 'SysRoute',
  meta: {
    title: '系统设置',
    auth: ['SysUser.show', 'SysRole.show', 'SysDirectoryCategory.show'],
    icon: 'ep:setting',
    expand: false,
  },
  children: [
    {
      path: 'user/index',
      name: 'SysUserIndex',
      component: () => import('@/views/sys/user/index.vue'),
      meta: {
        title: '用户管理',
        auth: 'SysUser.show',
        authPrefix: 'SysUser',
        icon: 'ant-design:user-outlined',
      },
    },
    {
      path: 'role/index',
      name: 'SysRoleIndex',
      component: () => import('@/views/sys/role/index.vue'),
      meta: {
        title: '角色管理',
        auth: 'SysRole.show',
        authPrefix: 'SysRole',
        icon: 'ant-design:usergroup-delete-outlined',
      },
    },
    {
      path: 'directory/index',
      name: 'DirectoryIndex',
      component: () => import('@/views/sys/directory/index.vue'),
      meta: {
        title: '字典管理',
        auth: 'SysDirectoryCategory.show',
        authPrefix: 'SysDirectoryCategory',
        icon: 'ep:memo',
      },
    },
  ],
}

export default routes
