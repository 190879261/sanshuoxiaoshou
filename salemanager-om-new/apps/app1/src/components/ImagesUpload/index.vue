<script setup lang="ts">
import { UploadAction } from '@/utils/const'

defineOptions({
  name: 'ImagesUpload',
})

const props = withDefaults(
  defineProps<{
    files?: any[]
    tag?: string
    max?: number
    size?: number
    width?: number
    height?: number
    ext?: string[]
    disabled?: boolean
    hideTips?: boolean
  }>(),
  {
    files: () => [],
    tag: 'attach',
    max: 3,
    size: 2 * 1024 * 1024,
    width: 100,
    height: 100,
    ext: () => ['jpg', 'jpeg', 'png', 'gif', 'bmp'],
    disabled: false,
    hideTips: true,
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

// imageList 只存 URL，用于 FaImageUpload 的 v-model
const imageList = ref<string[]>((props.files ?? []).map(f => f.FileWebPath))

watch(
  () => props.files,
  (val) => {
    imageList.value = (val ?? []).map(f => f.FileWebPath)
  },
)

// 删除时同步回 files
watch(imageList, (val) => {
  if (val.length < (props.files ?? []).length) {
    // 根据剩余 URL 过滤 files
    const remaining = (props.files ?? []).filter(f => val.includes(f.FileWebPath))
    emits('update:files', remaining)
  }
}, { deep: true })

function beforeUpload(file: File): boolean {
  const fileExt = file.name.split('.').pop()?.toLowerCase() ?? ''
  const isTypeOk = props.ext.includes(fileExt)
  const isSizeOk = file.size < props.size

  if (!isTypeOk) {
    useFaToast().error(`上传图片只支持 ${props.ext.join(' / ')} 格式！`)
    return false
  }
  if (!isSizeOk) {
    useFaToast().error(`上传图片大小不能超过 ${props.size / 1024 / 1024}MB！`)
    return false
  }
  return true
}

// 只负责返回 URL 供组件预览
function afterUpload(response: any): string {
  if (response?.StatusCode === 200 && response.Data?.[0]) {
    return response.Data[0].FileWebPath
  }
  return ''
}

// 组装完整文件信息并回填
function onSuccess(response: any, file: File) {
  if (response?.StatusCode === 200 && response.Data?.[0]) {
    const data = response.Data[0]
    const newFile = {
      // AttachId: 0,
      Id: 0,
      RefId: 0,
      // AttachType: props.attachType,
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
  <FaImageUpload
    v-model="imageList"
    :action="UploadAction"
    :headers="headers"
    :data="extraData"
    :max="max"
    :width="width"
    :height="height"
    :disabled="disabled"
    :before-upload="beforeUpload"
    :after-upload="afterUpload"
    :size="size"
    :hide-tips="hideTips"
    multiple
    @on-success="onSuccess"
  />
</template>
