// 账户名，只能数字、字母、下划线组成
const RegEx_AccountName = /^\w*$/

// 数字
const RegEx_Number = /^\d+$/

// 是不是有效的手机号
const RegEx_CellPhone = /^1[3-9,]\d{9}$/

// 是不是有效的金额，不允许为负，支持小数点两位
const RegEx_Money = /((^[1-9]\d*)|^0)(\.\d{0,2})?$/

// 是不是有效的金额，不允许为负，支持小数点三位
const RegEx_Money3 = /((^[1-9]\d*)|^0)(\.\d{0,3})?$/

// 是不是有效的金额，不允许为负，支持小数点四位
const RegEx_Money4 = /((^[1-9]\d*)|^0)(\.\d{0,4})?$/

// 是不是有效的金额，不允许为负，支持小数点五位
const RegEx_Money5 = /((^[1-9]\d*)|^0)(\.\d{0,5})?$/

// 是不是有效的金额，允许为负，支持小数点两位
const RegEx_MoneyMinus = /^-?(([1-9]\d*)|((0\.\d{1,2}|[1-9]\d*\.\d{1,2})))$/

// 是不是有效的金额，允许为负，支持小数点三位
const RegEx_MoneyMinus3 = /^-?(([1-9]\d*)|((0\.\d{1,2}|[1-9]\d*\.\d{1,3})))$/

// 是否为邮箱
const RegEx_Email = /\w+([-+.]\w+)*@\w+([-.]\w+)*\.\w+([-.]\w+)*/

// 是否为身份证号码
// eslint-disable-next-line regexp/no-useless-assertions
const RegEx_IdNo = /^(^[1-9]\d{7}((0\d)|(1[0-2]))(([0|12]\d)|3[01])\d{3}$)|(^[1-9]\d{5}[1-9]\d{3}((0\d)|(1[0-2]))(([0|12]\d)|3[01])((\d{4})|\d{3}X)$)$/i

// 是否为网址
const RegEX_WebUrl = /^https?:\/\/(?:[\w-]+\.)*[\w-]+(?::\d+)?(?:\/[\w\-.~:/?#[\]@!$&'()*+,;=%]*)?$/

// 文件上传地址
const UploadAction = `${import.meta.env.VITE_APP_API_BASEURL}/api/file/upload` // 'http://localhost:6300/api/file/upload'

// 树形组件属性
const TreeEleProps = ref<any>({
  children: 'Childs',
  label: 'Name',
})

// 发票税率
const TaxRateOptions = [
  { Label: '0', Value: 0 },
  { Label: '1', Value: 1 },
  { Label: '3', Value: 3 },
  { Label: '4', Value: 4 },
  { Label: '6', Value: 6 },
  { Label: '9', Value: 9 },
  { Label: '11', Value: 11 },
  { Label: '13', Value: 13 },
  { Label: '16', Value: 16 },
  { Label: '17', Value: 17 },
]

// 租期单位
const LeaseTermUnitOptions = [
  { Label: '年', Value: 1 },
  { Label: '月', Value: 2 },
  { Label: '日', Value: 3 },
  { Label: '时', Value: 4 },
]

const DatePickShortcuts = [
  {
    text: '今天',
    value: () => {
      const end = new Date()
      const start = new Date()
      return [start, end]
    },
  },
  {
    text: '昨天',
    value: () => {
      const end = new Date()
      const start = new Date()
      start.setTime(start.getTime() - 3600 * 1000 * 24 * 1)
      end.setTime(end.getTime() - 3600 * 1000 * 24 * 1)
      return [start, end]
    },
  },
  {
    text: '最近三天',
    value: () => {
      const end = new Date()
      const start = new Date()
      start.setTime(start.getTime() - 3600 * 1000 * 24 * 2)
      return [start, end]
    },
  },
  {
    text: '最近一周',
    value: () => {
      const end = new Date()
      const start = new Date()
      start.setTime(start.getTime() - 3600 * 1000 * 24 * 7)
      return [start, end]
    },
  },
  {
    text: '最近一个月',
    value: () => {
      const end = new Date()
      const start = new Date()
      start.setTime(start.getTime() - 3600 * 1000 * 24 * 30)
      return [start, end]
    },
  },
  {
    text: '最近三个月',
    value: () => {
      const end = new Date()
      const start = new Date()
      start.setTime(start.getTime() - 3600 * 1000 * 24 * 90)
      return [start, end]
    },
  },
  {
    text: '最近半年',
    value: () => {
      const end = new Date()
      const start = new Date()
      start.setTime(start.getTime() - 3600 * 1000 * 24 * 180)
      return [start, end]
    },
  },
  {
    text: '最近一年',
    value: () => {
      const end = new Date()
      const start = new Date()
      start.setTime(start.getTime() - 3600 * 1000 * 24 * 360)
      return [start, end]
    },
  },
]

export {
  DatePickShortcuts,
  LeaseTermUnitOptions,
  RegEx_AccountName,
  RegEx_CellPhone,
  RegEx_Email,
  RegEx_IdNo,
  RegEx_Money,
  RegEx_Money3,
  RegEx_Money4,
  RegEx_Money5,
  RegEx_MoneyMinus,
  RegEx_MoneyMinus3,
  RegEx_Number,
  RegEX_WebUrl,
  TaxRateOptions,
  TreeEleProps,
  UploadAction,
}
