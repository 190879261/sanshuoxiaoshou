interface EnumItem {
  Name: string
  Options: any[]
}

/**
 * 数字转中文，仅支持 0–99 的整数
 * @param n 数字
 * @returns 中文数字
 */
export function toChineseNumber(n: any) {
  if (!Number.isInteger(n) || n < 0 || n > 99) {
    throw new RangeError('仅支持 0–99 的整数')
  }

  const digits = '零一二三四五六七八九'

  if (n < 10) {
    return digits[n]
  }

  const tens = Math.floor(n / 10)
  const ones = n % 10

  if (tens === 1 && ones === 0) {
    return '十'
  }
  if (tens === 1) {
    return `十${digits[ones]}`
  }
  if (ones === 0) {
    return `${digits[tens]}十`
  }
  return `${digits[tens]}十${digits[ones]}`
}

/**
 * 计算不含税金额（四舍五入到两位小数）
 * @param totalAmount 含税金额，可以是 number 或 string
 * @param taxRate 税率（百分比，如 13 表示 13%），可以是 number 或 string
 * @returns 不含税金额（number），无效输入返回 0
 */
export function calcAmountExcludingTax(
  totalAmount?: number | string,
  taxRate?: number | string,
): number {
  const amount = Number.parseFloat(String(totalAmount ?? '').trim())
  const rate = Number.parseFloat(String(taxRate ?? '').trim())

  if (Number.isNaN(amount) || Number.isNaN(rate) || rate < 0) {
    return 0 // 无效输入时返回 0
  }

  const amountWithoutTax = amount / (1 + rate / 100)
  return Math.round(amountWithoutTax * 100) / 100 // 四舍五入到两位小数
}

/**
 * 计算含税总价（四舍五入到两位小数）
 * @param amountExclTax 不含税金额，可以是 number 或 string
 * @param taxRate 税率（百分比，如 13 表示 13%），可以是 number 或 string
 * @returns 含税总价（number），无效输入返回 0
 */
export function calcAmountIncludingTax(
  amountExclTax?: number | string,
  taxRate?: number | string,
): number {
  const amount = Number.parseFloat(String(amountExclTax ?? '').trim())
  const rate = Number.parseFloat(String(taxRate ?? '').trim())

  if (Number.isNaN(amount) || Number.isNaN(rate) || rate < 0) {
    return 0 // 无效输入时返回 0
  }

  const totalAmount = amount * (1 + rate / 100)
  return Math.round(totalAmount * 100) / 100 // 四舍五入到两位小数
}

/**
 * 获取枚举列表
 * @param data 服务器返回的列表
 * @param name 名称
 */
export function getEnumOptions(data: EnumItem[], name: string): any[] {
  const search = (data || []).filter((item: EnumItem) => item.Name === name)
  if (search.length === 0 || !search[0]) {
    return []
  }
  return search[0].Options
}

/**
 * 将文本中的\n替换为<br>
 * @param {string} text
 * @returns 新字符串
 */
export function multilineTextToHtml(text: string) {
  if (text) {
    return text.replace(/[\r\n]/g, '<br/>')
  }
  else {
    return ''
  }
}

/**
 * 移除json中空值的key
 * @param {*} data
 * @returns 新json对象
 */
export function removeJsonEmptyValueKey(data: any) {
  let y
  // eslint-disable-next-line prefer-const
  for (let x in data) {
    y = data[x]
    // eslint-disable-next-line style/max-statements-per-line
    if (y instanceof Object) { y = removeJsonEmptyValueKey(y) }
    if (y === 'null' || y === null || y === '' || typeof y === 'undefined' || (y instanceof Object && Object.keys(y).length === 0)) {
      delete data[x]
    }
  }
  return data
}

/**
 * List 分组
 * @param list 数组
 * @param field 分组的关键字
 */
export function listGroupBy<T>(list: T[], field: keyof T): { list: T[] }[] {
  const obj: { [key: string]: { list: T[] } } = {}

  for (const item of list) {
    const fieldValue = item[field] as string // Type assertion since keyof T can be number or symbol too

    if (fieldValue) { // Check if the field value exists (not null or undefined)
      obj[fieldValue] = obj[fieldValue] || { list: [] }
      obj[fieldValue].list.push(item)
    }
  }

  const att: { list: T[] }[] = []
  for (const key in obj) {
    if (Object.hasOwn(obj, key)) { // Avoid inherited properties
      att.push({ list: obj[key].list })
    }
  }

  return att
}

// // 分组使用示例
// interface MyItem {
//   type: string;
//   name: string;
//   value: number;
// }

// const myList: MyItem[] = [
//   { type: "A", name: "Item 1", value: 10 },
//   { type: "B", name: "Item 2", value: 20 },
//   { type: "A", name: "Item 3", value: 30 },
//   { type: "C", name: "Item 4", value: 40 },
//   { type: "B", name: "Item 5", value: 50 },
// ];

// const groupedList = listGroupBy(myList, "type");
// console.log(groupedList);

// // Example with optional field:

// interface MyItemOptional {
//     type?: string;
//     name: string;
//     value: number;
// }

// const myListOptional: MyItemOptional[] = [
//     { name: "Item 1", value: 10 },
//     { type: "B", name: "Item 2", value: 20 },
//     { type: "A", name: "Item 3", value: 30 },
//     { name: "Item 4", value: 40 },
//     { type: "B", name: "Item 5", value: 50 },
//   ];

//   const groupedListOptional = listGroupBy(myListOptional, "type");
//   console.log(groupedListOptional);
