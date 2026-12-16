<script setup lang="ts">
import { useClodopPrint } from '@/composables/useClodopPrint'

defineOptions({
  name: 'ClodopPrinterSelect',
})

withDefaults(
  defineProps<{
    size?: 'small' | 'default' | 'large'
    showTip?: boolean
  }>(),
  {
    size: 'default',
    showTip: true,
  },
)

const { ready, initialized, printers, printerName, printing, initPrinters } = useClodopPrint()

onMounted(() => {
  initPrinters()
})
</script>

<template>
  <div class="clodop-printer-select">
    <el-select v-model="printerName" :size="size" placeholder="默认打印机" :disabled="printing" class="w-full">
      <el-option value="" label="默认打印机" />
      <el-option v-for="item in printers" :key="item.name" :value="item.name" :label="item.name" />
    </el-select>
    <div v-if="showTip && initialized && !ready" class="clodop-printer-select__tip">
      未检测到打印控件，请先<a href="/downloads/prints.exe" download="prints.exe">下载安装 C-Lodop 打印控件</a>，安装后刷新页面重试
    </div>
  </div>
</template>

<style scoped>
.clodop-printer-select__tip {
  --uno: mt-2 text-[13px] text-orange;
}
</style>