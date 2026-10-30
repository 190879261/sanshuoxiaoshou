import { setSettings } from '@fantastic-admin/settings'

export default setSettings({
  app: {
    account: {
      auth: true,
      expiredMode: 'popup',
      multipleAccounts: true,
    },
    dynamicTitle: true,
  },
  theme: {
    sync: false,
    light: 'sky',
    dark: 'sky',
  },
  menu: {
    mode: 'single',
    style: 'arrow',
    subMenuUniqueExpand: false,
    subMenuCollapseButton: true,
  },
  topbar: {
    tabbar: true,
    switchTabbarAndToolbar: true,
    mode: 'sticky',
  },
  tabbar: {
    style: 'fashion',
    minMaxWidth: [
      'unset',
      'unset',
    ],
    icon: true,
    dblclickAction: 'reload',
    memory: true,
  },
  toolbar: {
    favorites: true,
    breadcrumb: {
      mainMenu: true,
    },
    menuSearch: {
      hotkeys: false,
    },
    notification: false,
    fullscreen: true,
    pageReload: true,
    colorScheme: true,
    layout: [
      'favorites',
      'breadcrumb',
      'menuSearch',
      '->',
      'notification',
      'pageReload',
      'i18n',
      'fullscreen',
      'colorScheme',
    ],
  },
  page: {
    hotkeys: false,
  },
})
