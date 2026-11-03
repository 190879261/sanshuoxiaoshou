<script setup lang="ts">
import api, { downloadFile } from '@/api'

const props = withDefaults(
  defineProps<{
    title?: string
    width?: string
    selectedIds?: string
    obj?: any
  }>(),
  {
    title: '导出采购列表',
    width: '18%',
    selectedIds: '',
    obj: () => ({}),
  },
)

const visible = defineModel<boolean>({
  default: false,
})

const formData = ref({
  Format: 'excel',
})

function onCancel() {
  visible.value = false
}

function onConfirm() {
  const { close } = useFaLoading({
    type: 'wave',
    text: '文件生成中...',
  })

  const postData = {
    format: formData.value.Format,
    ids: props.selectedIds,
  }

  api.post('/api/PurchaseRequest/export', postData).then(async (res: any) => {
    if (res.Succeeded) {
      useFaToast().success('生成成功！')
      const fileName = `采购列表.${formData.value.Format}`
      await downloadFile(res.Data, fileName)
      onCancel()
    }
    else {
      useFaToast().error(res.Data)
    }
  }).finally(() => {
    close()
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
                <el-tooltip content="选择导出的文件格式" placement="top-start">
                  <FaIcon name="i-ri:question-line" class="text-base text-orange cursor-help" />
                </el-tooltip>
              </div>
              <el-radio-group v-model="formData.Format" size="default">
                <el-radio-button label="excel" value="excel" />
                <el-radio-button label="pdf" value="pdf" />
              </el-radio-group>
            </div>
            <div v-if="selectedIds" class="setting-item">
              <div class="label">
                导出范围
              </div>
              <span class="text-orange font-bold">已选定 {{ selectedIds.split(',').length }} 条数据</span>
            </div>
            <div v-else class="setting-item">
              <div class="label">
                导出范围
              </div>
              <span class="text-blue font-bold">全部审批通过的数据</span>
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