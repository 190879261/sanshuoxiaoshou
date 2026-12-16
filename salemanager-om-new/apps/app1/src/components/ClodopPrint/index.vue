<script setup lang="ts">
import api from '@/api'
import { useClodopPrint } from '@/composables/useClodopPrint'

defineOptions({
  name: 'ClodopPrint',
})

const props = withDefaults(
  defineProps<{
    apiUrl: string
    method?: 'get' | 'post'
    payload?: Record<string, any>
    title?: string
    size?: 'small' | 'default' | 'large'
    printPlain?: boolean
  }>(),
  {
    method: 'post',
    payload: () => ({}),
    title: '打印任务',
    size: 'default',
    printPlain: false,
  },
)

const emit = defineEmits<{
  (e: 'done'): void
}>()

const { printing, runPrint } = useClodopPrint()

async function handlePrint(mode: 'preview' | 'print') {
  if (printing.value) {
    return
  }
  const { close } = useFaLoading({
    type: 'wave',
    text: '文件生成中...',
  })
  try {
    const res: any = props.method === 'get'
      ? await api.get(props.apiUrl)
      : await api.post(props.apiUrl, { ...props.payload, format: 'pdf', Format: 'pdf' })
    if (!res?.Succeeded) {
      useFaToast().error(String(res?.Data ?? '文件生成失败'))
      return
    }
    const fileUrl = String(res.Data ?? '')
    if (!fileUrl.toLowerCase().endsWith('.pdf')) {
      useFaToast().warning('PDF 转换服务不可用，暂时无法打印')
      return
    }
    const success = await runPrint({ url: fileUrl, title: props.title, mode })
    if (success) {
      emit('done')
    }
  }
  catch (error: any) {
    if (error?.message && !error?.Succeeded) {
      useFaToast().error('文件生成失败', {
        description: error.message,
      })
    }
  }
  finally {
    close()
  }
}
</script>

<template>
  <div class="clodop-print">
    <ElButton :size="size" :loading="printing" @click="handlePrint('preview')">
      <template #icon>
        <FaIcon name="i-ep:view" />
      </template>
      预览打印
    </ElButton>
    <ElButton type="primary" :plain="printPlain" :size="size" :loading="printing" @click="handlePrint('print')">
      <template #icon>
        <FaIcon name="i-ep:printer" />
      </template>
      打印
    </ElButton>
  </div>
</template>

<style scoped>
.clodop-print {
  --uno: inline-flex items-center gap-3;
}

.clodop-print .el-button {
  --uno: ml-0;
}
</style>