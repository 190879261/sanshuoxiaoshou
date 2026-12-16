import type { ClodopPrinter } from '@/utils/clodop'
import { CLODOP_NOT_INSTALLED, getClodopPrinters, loadClodop, printPdf } from '@/utils/clodop'

const PRINTER_NAME_STORAGE_KEY = 'clodop-printer-name'

const ready = ref(false)
const initialized = ref(false)
const printers = ref<ClodopPrinter[]>([])
const printerName = ref('')
const printing = ref(false)

let initPromise: Promise<void> | null = null

function readStoredPrinterName() {
  return localStorage.getItem(PRINTER_NAME_STORAGE_KEY) ?? ''
}

watch(printerName, (value) => {
  localStorage.setItem(PRINTER_NAME_STORAGE_KEY, value)
})

export function useClodopPrint() {
  function initPrinters() {
    if (initPromise) {
      return initPromise
    }
    initPromise = (async () => {
      const clodop = await loadClodop()
      initialized.value = true
      ready.value = !!clodop
      if (!clodop) {
        initPromise = null
        printers.value = []
        return
      }
      let list = getClodopPrinters()
      for (let attempt = 0; attempt < 3 && !list.length; attempt++) {
        await new Promise(resolve => setTimeout(resolve, 1000))
        list = getClodopPrinters()
      }
      printers.value = list
      const stored = readStoredPrinterName()
      printerName.value = list.some(item => item.name === stored) ? stored : ''
    })()
    return initPromise
  }

  async function runPrint(options: {
    url: string
    title?: string
    mode: 'preview' | 'print'
    copies?: number
  }) {
    if (printing.value) {
      return false
    }
    printing.value = true
    try {
      const printer = printers.value.find(item => item.name === printerName.value)
      await printPdf({ ...options, printer })
      useFaToast().success(options.mode === 'preview' ? '已打开打印预览窗口' : '已发送到打印机')
      return true
    }
    catch (error: any) {
      if (error?.message === CLODOP_NOT_INSTALLED) {
        useFaToast().warning('未检测到打印控件', {
          description: '请先下载安装 C-Lodop 打印控件，安装完成后刷新页面重试',
        })
      }
      else {
        useFaToast().error('打印失败', {
          description: error?.message ?? '请稍后重试',
        })
      }
      return false
    }
    finally {
      printing.value = false
    }
  }

  return {
    ready,
    initialized,
    printers,
    printerName,
    printing,
    initPrinters,
    runPrint,
  }
}