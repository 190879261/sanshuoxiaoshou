<script setup lang="ts">
import { UploadAction } from '@/utils/const'

defineOptions({
  name: 'FileUpload',
})

const props = withDefaults(
  defineProps<{
    files?: any[]
    tag?: string
    max?: number
    size?: number // 单位 bytes
    ext?: string[]
    multiple?: boolean
    disabled?: boolean
    hideTips?: boolean
  }>(),
  {
    files: () => [],
    tag: 'attach',
    max: 0,
    size: 100 * 1024 * 1024, // 默认 100MB
    ext: () => [], // 空数组表示不限制类型
    multiple: true,
    disabled: false,
    hideTips: false,
  },
)

const emits = defineEmits<{
  (e: 'update:files', value: any[]): void
  (e: 'success', response: any, file: File): void
}>()

const appAccountStore = useAppAccountStore()
const tokenHeadName = import.meta.env.VITE_APP_TOKEN_HEAD_NAME || 'Token'

const headers = computed(() => ({
  [tokenHeadName]: `Bearer ${appAccountStore.token}`,
}))

const extraData = computed(() => ({
  tag: props.tag,
}))

/**
 * FaFileUpload 的 v-model 是 FileItem[]
 * 用内部 ref 维护，回显时从 files 转换
 */
const fileList = ref(
  (props.files ?? []).map(f => ({
    name: f.name || f.FileName,
    size: f.FileSize ?? 0,
    url: f.FileWebPath,
    status: 'success' as const,
  })),
)

// 外部 files 变化时同步回显（如编辑场景赋初值）
watch(
  () => props.files,
  (val) => {
    fileList.value = (val ?? []).map(f => ({
      name: f.name || f.FileName,
      size: f.FileSize ?? 0,
      url: f.FileWebPath,
      status: 'success' as const,
    }))
  },
)

// 删除时同步回 files（FaFileUpload 内部删除会直接修改 fileList）
watch(fileList, (val) => {
  if (val.length < (props.files ?? []).length) {
    const remaining = (props.files ?? []).filter(f =>
      val.some(item => item.url === f.FileWebPath),
    )
    emits('update:files', remaining)
  }
}, { deep: true })

function beforeUpload(file: File): boolean {
  if (props.ext.length > 0) {
    const fileExt = file.name.split('.').pop()?.toLowerCase() ?? ''
    if (!props.ext.includes(fileExt)) {
      useFaToast().error(`只支持 ${props.ext.join(' / ')} 格式！`)
      return false
    }
  }
  if (file.size > props.size) {
    useFaToast().error(`文件大小不能超过 ${props.size / 1024 / 1024}MB！`)
    return false
  }
  return true
}

// 只返回 URL 供组件内部展示用
function afterUpload(response: any): string {
  if (response?.StatusCode === 200 && response.Data?.[0]) {
    return response.Data[0].FileWebPath
  }
  return ''
}

// 组装完整文件信息回填到 files
function onSuccess(response: any, file: File) {
  if (response?.StatusCode === 200 && response.Data?.[0]) {
    const data = response.Data[0]
    const newFile = {
      AttachId: 0,
      Id: 0,
      Version: 0,
      RefId: 0,
      FileExt: data.FileExt,
      FileName: data.FileName,
      FilePath: data.FilePath,
      FileSize: data.FileSize,
      FileType: data.FileType,
      FileWebPath: data.FileWebPath,
      name: data.FileSourceName,
      url: data.FileWebPath,
    }
    emits('update:files', [...(props.files ?? []), newFile])
  }
  emits('success', response, file)
}
</script>

<template>
  <FaFileUpload
    v-model="fileList"
    style="width: 260px;"
    :action="UploadAction"
    :headers="headers"
    :data="extraData"
    :max="max"
    :multiple="multiple"
    :disabled="disabled"
    :hide-tips="hideTips"
    :size="size"
    :before-upload="beforeUpload"
    :after-upload="afterUpload"
    @on-success="onSuccess"
  />
</template>
