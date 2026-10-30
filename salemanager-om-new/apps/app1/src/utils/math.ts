/**
 * 数值计算
 * 包含加减乘除四个方法，能确保浮点数运算不丢失精度
 *
 * 我们知道计算机编程语言里浮点数计算会存在精度丢失问题（或称舍入误差），其根本原因是二进制和实现位数限制有些数无法有限表示
 * 以下是十进制小数对应的二进制表示
 *      0.1 >> 0.0001 1001 1001 1001…（1001无限循环）
 *      0.2 >> 0.0011 0011 0011 0011…（0011无限循环）
 * 计算机里每种数据类型的存储是一个有限宽度，比如 JavaScript 使用 64 位存储数字类型，因此超出的会舍去。舍去的部分就是精度丢失的部分。
 *
 * ** method **
 *  add / subtract / multiply /divide
 *
 * ** explame **
 *  0.1 + 0.2 == 0.30000000000000004 （多了 0.00000000000004）
 *  0.2 + 0.4 == 0.6000000000000001  （多了 0.0000000000001）
 *  19.9 * 100 == 1989.9999999999998 （少了 0.0000000000002）
 *
 * math.add(0.1, 0.2) >> 0.3
 * math.multiply(19.9, 100) >> 1990
 *
 */

/**
 * 判断是否为一个整数
 * @param {number} obj 数字
 * @return {boolean} true/false
 */
export function isInteger(obj: number): boolean {
  return Math.floor(obj) === obj
}

/**
 * 将一个浮点数转成整数，返回整数和倍数。如 3.14 >> 314，倍数是 100
 * @param {number} floatNum 小数
 * @return {object} {times:100, num: 314}
 */
export function toInteger(floatNum: number): { times: number, num: number } {
  const ret = { times: 1, num: 0 }
  const isNegative = floatNum < 0
  if (isInteger(floatNum)) {
    ret.num = floatNum
    return ret
  }
  const strfi = `${floatNum}`
  const dotPos = strfi.indexOf('.')
  const len = strfi.substring(dotPos + 1).length
  const times = 10 ** len
  let intNum = Number.parseInt(String(Math.abs(floatNum) * times + 0.5), 10)
  ret.times = times
  if (isNegative) {
    intNum = -intNum
  }
  ret.num = intNum
  return ret
}

/**
 * 浮点型数字运算精度丢失修复
 * @param {number} n 小数
 * @param {number} d 小数位数
 */
export function numbertoFixed(n: number, d?: number): number {
  // 判断是小数
  const isFloat = Number.parseInt(n.toString()) < Number.parseFloat(n.toString())

  if (typeof d === 'undefined') {
    // 获取浮点型数值的小数位数
    d = isFloat ? (n.toString()).split('.')[1].length : 0
  }

  if (isFloat) {
    n = Number(n)
    d = Number(d)
    n = n * 10 ** d
    n = Math.round(n)
    n = Number(n)
    n = n / 10 ** d
    n = Number(n.toFixed(d))
  }
  else {
    n = Number(n)
  }

  return n
}

function getDecimalLength(n: number): number {
  const parts = n.toString().split('.')
  return parts.length > 1 ? parts[1].length : 0
}

/**
 * 加法
 */
export function add(arg1: number, arg2: number) {
  const r1 = getDecimalLength(arg1)
  const r2 = getDecimalLength(arg2)
  const m = 10 ** Math.max(r1, r2)
  return (multiply(arg1, m) + multiply(arg2, m)) / m
}

/**
 * 减法
 */
export function subtract(arg1: number, arg2: number) {
  const r1 = getDecimalLength(arg1)
  const r2 = getDecimalLength(arg2)
  const m = 10 ** Math.max(r1, r2)
  return (multiply(arg1, m) - multiply(arg2, m)) / m
}

/**
 * 乘法
 */
export function multiply(arg1: number, arg2: number) {
  const r1 = getDecimalLength(arg1)
  const r2 = getDecimalLength(arg2)
  const m = r1 + r2
  const n1 = Number(arg1.toString().replace('.', ''))
  const n2 = Number(arg2.toString().replace('.', ''))
  return (n1 * n2) / 10 ** m
}

/**
 * 除法
 */
export function divide(arg1: number, arg2: number) {
  const r1 = getDecimalLength(arg1)
  const r2 = getDecimalLength(arg2)
  const n1 = Number(arg1.toString().replace('.', ''))
  const n2 = Number(arg2.toString().replace('.', ''))
  return (n1 / n2) * 10 ** (r2 - r1)
}
