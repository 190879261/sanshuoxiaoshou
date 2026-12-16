import { fetchFileBlob } from '@/api'

const SCRIPT_SOURCES = [
  'http://localhost:8000/CLodopfuncs.js?priority=2',
  'http://localhost:18000/CLodopfuncs.js?priority=1',
  'https://localhost:8443/CLodopfuncs.js?priority=0',
]

const SCRIPT_TIMEOUT = 4000

export const CLODOP_NOT_INSTALLED = 'CLODOP_NOT_INSTALLED'

export interface ClodopPrinter {
  index: number
  name: string
}

export interface ClodopPrintOptions {
  url: string
  title?: string
  printer?: ClodopPrinter
  copies?: number
  mode: 'preview' | 'print'
}

let loadPromise: Promise<Record<string, any> | null> | null = null

export function getClodopInstance(): Record<string, any> | null {
  const win = window as any
  if (typeof win.getCLodop === 'function') {
    return win.getCLodop() ?? null
  }
  return win.CLODOP ?? null
}

function tryLoadScript(src: string): Promise<boolean> {
  return new Promise((resolve) => {
    let finished = false
    const finish = (value: boolean) => {
      if (finished) {
        return
      }
      finished = true
      resolve(value)
    }
    const script = document.createElement('script')
    script.src = src
    script.async = true
    script.onload = () => finish(!!getClodopInstance())
    script.onerror = () => finish(false)
    document.head.appendChild(script)
    window.setTimeout(() => finish(!!getClodopInstance()), SCRIPT_TIMEOUT)
  })
}

export function loadClodop(): Promise<Record<string, any> | null> {
  const instance = getClodopInstance()
  if (instance) {
    return Promise.resolve(instance)
  }
  if (!loadPromise) {
    loadPromise = (async () => {
      for (const src of SCRIPT_SOURCES) {
        if (await tryLoadScript(src)) {
          return getClodopInstance()
        }
      }
      loadPromise = null
      return null
    })()
  }
  return loadPromise
}

export function getClodopPrinters(): ClodopPrinter[] {
  const clodop = getClodopInstance()
  if (!clodop || typeof clodop.GET_PRINTER_COUNT !== 'function') {
    return []
  }
  const count = Number(clodop.GET_PRINTER_COUNT()) || 0
  const printers: ClodopPrinter[] = []
  for (let index = 0; index < count; index++) {
    const name = String(clodop.GET_PRINTER_NAME(index) ?? '')
    if (name) {
      printers.push({ index, name })
    }
  }
  return printers
}

async function fetchFileAsBase64(url: string) {
  const blob = await fetchFileBlob(url)
  return new Promise<string>((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => {
      const result = String(reader.result ?? '')
      resolve(result.slice(result.indexOf(',') + 1))
    }
    reader.onerror = () => reject(new Error('PDF 文件读取失败'))
    reader.readAsDataURL(blob)
  })
}

export async function printPdf(options: ClodopPrintOptions) {
  const clodop = await loadClodop()
  if (!clodop) {
    throw new Error(CLODOP_NOT_INSTALLED)
  }
  const content = await fetchFileAsBase64(options.url)
  clodop.PRINT_INIT(options.title || '打印任务')
  if (options.printer) {
    clodop.SET_PRINTER_INDEX(options.printer.name.includes(',') ? options.printer.index : options.printer.name)
  }
  if (options.copies && options.copies > 0) {
    clodop.SET_PRINT_COPIES(options.copies)
  }
  clodop.ADD_PRINT_PDF(0, 0, '100%', '100%', content)
  if (options.mode === 'preview') {
    clodop.PREVIEW()
  }
  else {
    clodop.PRINT()
  }
}