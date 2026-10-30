<script setup lang="ts">
import api from '@/api'
// import { getEnumOptions } from '@/utils/common'
// import dayjs from '@/utils/dayjs'

const props = withDefaults(
  defineProps<{
    title?: string
    width?: string
    id: number
    obj: any
  }>(),
  {
    title: '导出发货单',
    width: '18%',
    // search: {},
    // defaultCheckValue: 0,
  },
)

// const emits = defineEmits<{
//   ok: [data: any]
// }>()

const visible = defineModel<boolean>({
  default: false,
})

const formData = ref({
  Id: props.obj.Id,
  Format: 'excel',
  ShowBrand: false,
  ShowSpec: false,
  ShowPrice: false,
  Outbound: '',
  Title: `${props.obj.Name} - 发货清单`,
  Remark: props.obj.Remark,
  ExpressNo: '',
})

onMounted(() => {
  // 1
})

function onCancel() {
  visible.value = false
}

function onConfirm() {
  const { close } = useFaLoading({
    type: 'wave',
    text: '文件生成中...',
  })

  const postData = { ...formData.value }
  api.post('/api/OrderSale/export2', postData).then((res: any) => {
    if (res.Succeeded) {
      useFaToast().success('生成成功！')
      window.open(res.Data)
      onCancel()
    }
    else {
      useFaToast().error(res.Data)
    }
  }).finally(() => {
    close ()
  })
}
</script>

<template>
  <div>
    <el-dialog v-model="visible" :title="title" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <div class="dialog-border">
          <div class="form-setting">
            <div class="setting-item">
              <div class="label">
                文件格式
                <el-tooltip content="导出的文件格式" placement="top-start">
                  <FaIcon name="i-ri:question-line" class="text-base text-orange cursor-help" />
                </el-tooltip>
              </div>
              <el-radio-group v-model="formData.Format" size="default">
                <el-radio-button label="excel" value="excel" />
                <el-radio-button label="pdf" value="pdf" />
              </el-radio-group>
            </div>
            <!-- <div class="setting-item">
              <div class="label">
                品牌显示
                <el-tooltip content="是否包含品牌信息" placement="top-start">
                  <FaIcon name="i-ri:question-line" class="text-base text-orange cursor-help" />
                </el-tooltip>
              </div>
              <el-switch v-model="formData.ShowBrand" size="large" inline-prompt active-text="显示" inactive-text="不显示" />
            </div>
            <div class="setting-item">
              <div class="label">
                规格显示
                <el-tooltip content="是否包含规格信息" placement="top-start">
                  <FaIcon name="i-ri:question-line" class="text-base text-orange cursor-help" />
                </el-tooltip>
              </div>
              <el-switch v-model="formData.ShowSpec" size="large" inline-prompt active-text="显示" inactive-text="不显示" />
            </div>
            <div class="setting-item">
              <div class="label">
                价格显示
                <el-tooltip content="是否包含价格信息" placement="top-start">
                  <FaIcon name="i-ri:question-line" class="text-base text-orange cursor-help" />
                </el-tooltip>
              </div>
              <el-switch v-model="formData.ShowPrice" size="large" inline-prompt active-text="显示" inactive-text="不显示" />
            </div> -->
            <div class="setting-item">
              <div class="label">
                标题
                <el-tooltip content="文档顶部显示的标题" placement="top-start">
                  <FaIcon name="i-ri:question-line" class="text-base text-orange cursor-help" />
                </el-tooltip>
              </div>
              <el-input v-model="formData.Title" size="large" placeholder="请输入" />
            </div>
            <div class="setting-item">
              <div class="label">
                备注
                <el-tooltip content="文档底部显示的备注信息" placement="top-start">
                  <FaIcon name="i-ri:question-line" class="text-base text-orange cursor-help" />
                </el-tooltip>
              </div>
              <el-input v-model="formData.Remark" type="textarea" :autosize="{ minRows: 3, maxRows: 5 }" maxlength="2000" clearable show-word-limit placeholder="请输入" />
            </div>
            <div class="setting-item">
              <div class="label">
                出库人
                <el-tooltip content="负责出库的人员名称" placement="top-start">
                  <FaIcon name="i-ri:question-line" class="text-base text-orange cursor-help" />
                </el-tooltip>
              </div>
              <el-input v-model="formData.Outbound" size="large" maxlength="30" placeholder="请输入" />
            </div>
            <div class="setting-item">
              <div class="label">
                快递单号
                <el-tooltip content="如果配送方式为快递，则填写快递单号" placement="top-start">
                  <FaIcon name="i-ri:question-line" class="text-base text-orange cursor-help" />
                </el-tooltip>
              </div>
              <el-input v-model="formData.ExpressNo" size="large" maxlength="30" placeholder="请输入" />
            </div>
          </div>
        </div>
      </template>
      <template #footer>
        <ElButton size="large" @click="onCancel">
          取消
        </ElButton>
        <ElButton type="primary" size="large" @click="onConfirm">
          导出
        </ElButton>
      </template>
    </el-dialog>
  </div>
</template>

<style scoped>
.form-setting {
  --uno: flex flex-col gap-4;

  .setting-item {
    --uno: flex items-center justify-between gap-4;

    .label {
      --uno: flex items-center flex-shrink-0 gap-2 text-[15px] font-bold;
    }
  }
}
</style>
