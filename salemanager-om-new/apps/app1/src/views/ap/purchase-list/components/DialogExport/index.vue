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
    width: '460px',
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
      const isPdf = String(res.Data).toLowerCase().endsWith('.pdf')
      if (formData.value.Format === 'pdf' && !isPdf) {
        useFaToast().warning('PDF 转换服务不可用，已改为导出 Excel 文件')
      }
      const fileName = isPdf ? '采购列表.pdf' : '采购列表.xlsx'
      const ok = await downloadFile(res.Data, fileName)
      if (ok) onCancel()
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
                <el-tooltip content="导出的文件格式" placement="top-start">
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
            <div class="setting-item">
              <div class="label">
                打印机
                <el-tooltip content="选择打印时使用的打印机" placement="top-start">
                  <FaIcon name="i-ri:question-line" class="text-base text-orange cursor-help" />
                </el-tooltip>
              </div>
              <ClodopPrinterSelect class="w-[220px]" />
            </div>
          </div>
        </div>
      </template>
      <template #footer>
        <div class="dialog-footer">
          <ElButton size="large" @click="onCancel">
            取消
          </ElButton>
          <ClodopPrint
            api-url="/api/PurchaseRequest/export"
            :payload="{ ids: selectedIds }"
            title="采购列表"
            size="large"
            print-plain
            @done="onCancel"
          />
          <ElButton type="primary" size="large" @click="onConfirm">
            导出
          </ElButton>
        </div>
      </template>
    </el-dialog>
  </div>
</template>

<style scoped>
.dialog-footer {
  --uno: flex items-center justify-end gap-3;

  .el-button {
    --uno: ml-0;
  }
}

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