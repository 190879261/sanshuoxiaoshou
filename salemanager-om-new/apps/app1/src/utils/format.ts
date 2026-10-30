/**
 * 数字格式化帮助类
 */

// eslint-disable-next-line jsdoc/require-returns-check
/**
 * 格式金额，默认保留两位小数，并格式化为千分位
 * @param {number} number 要格式化的数字
 * @param {number} decimals 保留几位小数
 * @returns {string | null} dec_point 小数点符号
 * @returns {string | null} thousands_sep 千分位符号
 * @returns {string | null} roundtag 舍入参数("ceil" 向上取,"floor"向下取,"round" 四舍五入)，默认:round
 */
export function formatMoney(
  number: number | string,
  decimals?: number,
  dec_point?: string,
  thousands_sep?: string,
  roundtag?: string,
): string {
  if (!number) {
    number = 0
  }
  if (!decimals) {
    decimals = 2 // 默认保留2位小数
  }
  if (!dec_point) {
    dec_point = '.'
  }
  if (!thousands_sep) {
    thousands_sep = ','
  }
  if (!roundtag) {
    roundtag = 'round'
  }

  // eslint-disable-next-line regexp/no-obscure-range
  number = (`${number}`).replace(/[^+-Ee]/g, '')
  roundtag = roundtag || 'ceil' // "ceil","floor","round"

  const n = !Number.isFinite(+number) ? 0 : +number
  const prec = !Number.isFinite(+decimals) ? 0 : Math.abs(decimals)
  const sep = typeof thousands_sep === 'undefined' ? ',' : thousands_sep
  const dec = typeof dec_point === 'undefined' ? '.' : dec_point

  const toFixedFix = (n: number, prec: number): string => {
    const k = 10 ** prec
    return `${Number.parseFloat(Math[roundtag as 'round' | 'ceil' | 'floor'](Number.parseFloat((n * k).toFixed(prec * 2))).toFixed(prec * 2)) / k}`
  }

  const s: string[] = (prec ? toFixedFix(n, prec) : `${Math.round(n)}`).split('.')
  const re = /(-?\d+)(\d{3})/
  while (re.test(s[0])) {
    s[0] = s[0].replace(re, `$1${sep}$2`)
  }

  if ((s[1] || '').length < prec) {
    s[1] = s[1] || ''
    s[1] += Array.from({ length: prec - s[1].length + 1 }).join('0')
  }

  let result = s.join(dec).replace(/(0+)$/g, '')

  if (result.indexOf('.') === result.length - 1) {
    result = result.substring(0, result.length - 1)
  }

  return result
}

/**
 * 数字格式化
 * @param {number} number 要格式化的数字
 */
export function formatNumber(number: number | string): number {
  return Number.isNaN(Number(number)) ? 0 : Number(number)
}

/**
 * 格式化单位为分的金额
 * @param {number} centsNumber 金额/单位分
 */
export function formatCentsMoney(centsNumber: number | string): string {
  if (typeof centsNumber !== 'number' && typeof centsNumber !== 'string') {
    return '0.00'
  }
  const num = typeof centsNumber === 'string' ? Number(centsNumber) : centsNumber
  return formatMoney(num / 100, 2, '.', ',')
}
