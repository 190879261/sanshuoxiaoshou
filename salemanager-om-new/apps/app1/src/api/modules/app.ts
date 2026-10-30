import api from '../index'

export default {
  // 后端获取路由数据
  routeList: () => api.get('app/route/list', {
    fake: true,
  }),

  // 登录
  login: (data: {
    CellPhone: string
    Password: string
  }) => api.post('api/account/login', data, {
    headers: {
      hideErrorDialog: false,
    },
  }),
  // login: (data: {
  //   account: string
  //   password: string
  // }) => api.post('app/account/login', data, {
  //   fake: true,
  // }),

  // 获取用户信息
  getUserInfo: () => api.post('api/Current/get/user/info'),

  // 获取权限
  permission: () => api.get('api/Current/get/permission/list', {
    // fake: true,
  }),

  // 修改密码
  passwordEdit: (data: {
    password: string
    newPassword: string
  }) => api.post('api/Current/modify/password', {
    OldPassword: data.password,
    NewPassword: data.newPassword,
  }),

  // 获取偏好设置
  preferences: () => api.get('app/preferences', {
    fake: true,
  }),

  // 修改偏好设置
  preferencesEdit: (preferences: string) => api.post('app/preferences/edit', {
    preferences,
  }, {
    fake: true,
  }),

  // 获取标签栏固定标签页数据
  tabbar: () => api.get('app/tabbar', {
    fake: true,
  }),

  // 修改标签栏固定标签页数据
  tabbarEdit: (tabbar: string) => api.post('app/tabbar/edit', {
    tabbar,
  }, {
    fake: true,
  }),

  // 获取收藏夹
  favorites: () => api.get('app/toolbar/favorites', {
    fake: true,
  }),

  // 修改收藏夹
  favoritesEdit: (favorites: string) => api.post('app/toolbar/favorites/edit', {
    favorites,
  }, {
    fake: true,
  }),

  // 获取通知未读数
  notificationUnread: () => api.get('app/notification/unread', {
    fake: true,
  }),

  // 获取通知未读列表
  notificationList: () => api.get('app/notification/list', {
    fake: true,
  }),
}
