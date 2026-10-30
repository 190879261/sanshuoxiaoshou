<script setup lang="ts">
import { UploadAction } from '@/utils/const'

defineOptions({
  name: 'ImageUpload',
})

const props = withDefaults(
  defineProps<{
    url?: string // 在线访问地址（用于回显展示）
    urlStore?: string // 提交给后台的地址（不含域名）
    tag?: string
    size?: number // 文件大小上限，单位 bytes
    width?: number
    height?: number
    ext?: string[]
    disabled?: boolean
    hideTips?: boolean
  }>(),
  {
    url: '',
    urlStore: '',
    tag: 'attach',
    size: 2 * 1024 * 1024, // 默认 2MB
    width: 100,
    height: 100,
    ext: () => ['jpg', 'jpeg', 'png', 'gif', 'bmp'],
    disabled: false,
    hideTips: true,
  },
)

const emits = defineEmits<{
  (e: 'update:url', value: string): void
  (e: 'update:urlStore', value: string): void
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

// 用内部 ref 作为组件的真实 v-model
const imageList = ref<string[]>(props.url ? [props.url] : [])

watch(
  () => props.url,
  (val) => {
    imageList.value = val ? [val] : []
  },
)

watch(imageList, (val) => {
  if (val.length === 0) {
    emits('update:url', '')
    emits('update:urlStore', '')
  }
}, { deep: true })

function beforeUpload(file: File): boolean {
  const fileExt = file.name.split('.').pop()?.toLowerCase() ?? ''
  const isTypeOk = props.ext.includes(fileExt)
  const isSizeOk = file.size / 1024 / 1024 < props.size

  if (!isTypeOk) {
    useFaToast().error(`上传图片只支持 ${props.ext.join(' / ')} 格式！`)
    return false
  }
  if (!isSizeOk) {
    useFaToast().error(`上传图片大小不能超过 ${props.size}MB！`)
    return false
  }
  return true
}

function afterUpload(response: any): string {
  if (response?.StatusCode === 200 && response.Data?.[0]) {
    const webPath = response.Data[0].FileWebPath
    const filePath = response.Data[0].FilePath
    emits('update:urlStore', filePath)
    emits('update:url', webPath)
    nextTick(() => {
      imageList.value = [webPath]
    })
    return webPath
  }
  return ''
}

function onSuccess(response: any, file: File) {
  emits('success', response, file)
}
</script>

<template>
  <FaImageUpload
    v-model="imageList"
    :action="UploadAction"
    :headers="headers"
    :data="extraData"
    :max="1"
    :width="width"
    :height="height"
    :disabled="disabled"
    :before-upload="beforeUpload"
    :after-upload="afterUpload"
    :size="size"
    :hide-tips="hideTips"
    @on-success="onSuccess"
  />
</template>
