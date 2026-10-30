import apiApp from '@/api/modules/app'
import router from '@/router'
import eventBus from '@/utils/eventBus'

interface accountItem {
  token: string
  account: string
  nickname: string
  avatar: string
}

export const useAppAccountStore = defineStore(
  'appAccount',
  () => {
    const appSettingsStore = useAppSettingsStore()
    const appTabbarStore = useAppTabbarStore()
    const appRouteStore = useAppRouteStore()
    const appMenuStore = useAppMenuStore()

    // 账号信息
    const token = ref(localStorage.getItem('token') ?? '')
    const account = ref(localStorage.getItem('account') ?? '')
    const nickname = ref(localStorage.getItem('nickname') ?? '')
    const avatar = ref(localStorage.getItem('avatar') ?? '')

    // 用户信息
    const userInfo = ref<any>({})

    // 权限信息
    const permissions = ref<string[]>([])

    // 多账号信息
    const multipleAccounts = ref<accountItem[]>([])

    // 登录状态
    const isLogin = computed(() => {
      if (token.value) {
        return true
      }
      return false
    })

    // 登录
    async function login(data: {
      // account: string
      // password: string
      CellPhone: string
      Password: string
    }) {
      const res = await apiApp.login(data) as any
      localStorage.setItem('account', data.CellPhone)
      localStorage.setItem('token', res.Data)
      // localStorage.setItem('avatar', res.data.avatar)
      account.value = data.CellPhone
      token.value = res.Data
      nickname.value = '' // res.data.nickname
      avatar.value = ''// res.data.avatar
      if (appSettingsStore.settings.app.account.multipleAccounts) {
        multipleAccountsAdd({
          account: data.CellPhone,
          token: res.Data,
          nickname: '', // res.data.nickname,
          avatar: '', // res.data.avatar,
        })
      }
    }

    // 手动登出
    function logout(redirect = router.currentRoute.value.fullPath) {
      localStorage.removeItem('token')
      token.value = ''
      router.push({
        name: 'login',
        query: {
          ...(redirect !== appSettingsStore.settings.app.home.fullPath && router.currentRoute.value.name !== 'login' && { redirect }),
        },
      }).then(logoutCleanStatus)
    }
    // 请求登出
    function requestLogout() {
      if (appSettingsStore.settings.app.account.expiredMode === 'redirect' || !appRouteStore.isGenerate) {
        localStorage.removeItem('token')
        token.value = ''
        router.push({
          name: 'login',
          query: {
            ...(
              router.currentRoute.value.fullPath !== appSettingsStore.settings.app.home.fullPath
              && router.currentRoute.value.name !== 'login'
              && {
                redirect: router.currentRoute.value.fullPath,
              }
            ),
          },
        }).then(logoutCleanStatus)
      }
      else {
        // 此处仅清除 localStorage 中登录状态的变量，以保证在弹出登录窗口模式下页面展示依旧正常
        localStorage.removeItem('token')
        eventBus.emit('global-login-again-visible')
      }
    }
    // 登出后清除状态
    function logoutCleanStatus() {
      const logoutAccount = account.value
      localStorage.removeItem('account')
      localStorage.removeItem('avatar')
      localStorage.removeItem('nickname')
      account.value = ''
      avatar.value = ''
      nickname.value = ''
      permissions.value = []
      userInfo.value = {}
      appSettingsStore.updateSettings({}, true)
      appTabbarStore.clean()
      appRouteStore.removeRoutes()
      appMenuStore.setActived(0)
      multipleAccountsRemove(logoutAccount)
    }

    // 获取用户信息
    async function getUserInfo() {
      const res = await apiApp.getUserInfo() as any
      userInfo.value = res.Data
      if (res.Data.Avatar) {
        avatar.value = res.Data.Avatar
        multipleAccountsUpdateAvatar(res.Data.CellPhone, res.Data.Avatar)
      }
      nickname.value = res.Data.UserName
      multipleAccountsUpdateNickname(res.Data.CellPhone, res.Data.UserName)
    }

    // 获取权限
    async function getPermissions() {
      const res = await apiApp.permission() as any
      permissions.value = res.Data || []
    }

    // 修改头像
    async function editUserAvatar(newAvatar: string) {
      if (newAvatar) {
        avatar.value = newAvatar
        userInfo.value.Avatar = newAvatar
      }
    }

    // 修改用户名，接口传来token，更新本地token，重新拉取用户信息
    async function editUserName(userName: string) {
      if (userName) {
        nickname.value = userName
        userInfo.value.UserName = userName
      }
    }

    // 修改密码
    async function editPassword(data: {
      password: string
      newPassword: string
    }) {
      return await apiApp.passwordEdit(data)
    }

    // 多账号登录
    async function multipleAccountsCheck(data: {
      account: string
      password: string
    }) {
      const res = await apiApp.login({
        CellPhone: data.account,
        Password: data.password,
      }) as any
      multipleAccountsAdd({
        token: res.Data,
        account: data.account,
        nickname: '', // res.data.nickname,
        avatar: '', // res.data.avatar,
      })
    }

    function multipleAccountsAdd(accItem: accountItem) {
      const index = multipleAccounts.value.findIndex(item => item.account === accItem.account)
      if (index !== -1) {
        multipleAccounts.value[index] = accItem
      }
      else {
        multipleAccounts.value.push(accItem)
      }
    }

    // 更新多账号中的头像
    function multipleAccountsUpdateAvatar(acc: string, avatar: string) {
      const index = multipleAccounts.value.findIndex(item => item.account === acc)
      if (index !== -1) {
        multipleAccounts.value[index].avatar = avatar
      }
    }

    // 更新多账号中的昵称
    function multipleAccountsUpdateNickname(acc: string, nickname: string) {
      const index = multipleAccounts.value.findIndex(item => item.account === acc)
      if (index !== -1) {
        multipleAccounts.value[index].nickname = nickname
      }
    }

    function multipleAccountsRemove(acc?: accountItem['account']) {
      if (acc) {
        multipleAccounts.value = multipleAccounts.value.filter(item => item.account !== acc)
      }
      else {
        multipleAccounts.value = []
      }
    }

    // 切换账号
    function multipleAccountsSwitch(acc: string) {
      const item = multipleAccounts.value.find(item => item.account === acc)
      if (item) {
        localStorage.setItem('account', item.account)
        localStorage.setItem('token', item.token)
        localStorage.setItem('nickname', item.nickname)
        localStorage.setItem('avatar', item.avatar)
        window.location.reload()
      }
    }

    // 锁屏
    function lock() {
      localStorage.removeItem('token')
    }

    // 解锁
    function unlock() {
      localStorage.setItem('token', token.value)
    }

    return {
      token,
      account,
      avatar,
      nickname,
      userInfo,
      permissions,
      multipleAccounts,
      isLogin,
      login,
      logout,
      requestLogout,
      getUserInfo,
      getPermissions,
      editUserAvatar,
      editUserName,
      editPassword,
      multipleAccountsCheck,
      multipleAccountsAdd,
      multipleAccountsRemove,
      multipleAccountsSwitch,
      lock,
      unlock,
    }
  },
  {
    persist: {
      pick: ['multipleAccounts'],
    },
  },
)
