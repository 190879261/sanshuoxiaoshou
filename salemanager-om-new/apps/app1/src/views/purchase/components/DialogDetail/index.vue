<script setup lang="ts">
import dayjs from 'dayjs'
import api from '@/api'

const props = withDefaults(
  defineProps<{
    width?: string
    dataId: number
  }>(),
  {
    width: '50%',
    dataId: 0,
  },
)

const visible = defineModel<boolean>({
  default: false,
})

const loading = ref(false)
const formData = ref<any>({})
const historyList = ref<any[]>([])

function getDataInfo() {
  loading.value = true
  api.get('api/PurchaseRequest/get/info', { params: { id: props.dataId } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      formData.value = res.Data
      getHistoryList()
    }
  })
}

function getHistoryList() {
  api.get('api/PurchaseRequest/get/approve-history', { params: { purchaseRequestId: props.dataId } }).then((res: any) => {
    if (res.Succeeded) {
      historyList.value = res.Data ?? []
    }
  })
}

function getStatusTagType(status: number) {
  if (status === 1) return 'warning'
  if (status === 2) return 'success'
  if (status === 4) return 'info'
  return 'danger'
}

function onCancel() {
  visible.value = false
}

onMounted(() => {
  getDataInfo()
})
</script>

<template>
  <div>
    <el-dialog v-model="visible" title="采购申请详情" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <el-form label-width="120px" label-suffix="：" class="form-edit">
          <el-row>
            <el-col :span="12">
              <el-form-item label="申请编号">
                <span>{{ formData.Code }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="状态">
                <el-tag :type="getStatusTagType(formData.Status)">
                  {{ formData.StatusName }}
                </el-tag>
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="标题">
                <span>{{ formData.Title }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="原料分类">
                <span>{{ formData.RawCategory }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="原料编号">
                <span>{{ formData.RawCode }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="型号规格">
                <span>{{ formData.Spec }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="采购数量">
                <span>{{ formData.Quantity?.toFixed(2) }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="单位">
                <span>{{ formData.Unit }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="采购预算">
                <span>¥{{ formData.Budget?.toFixed(2) }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="采购方式">
                <span>{{ formData.PurchaseMethodName }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="供应商">
                <span>{{ formData.SupplierName }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="申请人">
                <span>{{ formData.ApplicantName }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="申请时间">
                <span>{{ formData.ApplyTime ? dayjs(formData.ApplyTime).format('YYYY-MM-DD') : '' }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="备注">
                <span>{{ formData.Remark }}</span>
              </el-form-item>
            </el-col>
            <el-col v-if="formData.Status !== 1" :span="12">
              <el-form-item label="审批人">
                <span>{{ formData.ApproverName }}</span>
              </el-form-item>
            </el-col>
            <el-col v-if="formData.Status !== 1" :span="12">
              <el-form-item label="审批时间">
                <span>{{ formData.ApproveTime ? dayjs(formData.ApproveTime).format('YYYY-MM-DD HH:mm') : '' }}</span>
              </el-form-item>
            </el-col>
            <el-col v-if="formData.Status !== 1" :span="24">
              <el-form-item label="审批意见">
                <span>{{ formData.ApproveOpinion }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="创建人">
                <span>{{ formData.CreatedUserName }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="创建时间">
                <span>{{ formData.CreatedTime ? dayjs(formData.CreatedTime).format('YYYY-MM-DD HH:mm') : '' }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="修改人">
                <span>{{ formData.UpdatedUserName }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="修改时间">
                <span>{{ formData.UpdatedTime ? dayjs(formData.UpdatedTime).format('YYYY-MM-DD HH:mm') : '' }}</span>
              </el-form-item>
            </el-col>
          </el-row>
        </el-form>

        <el-divider v-if="historyList.length > 0" content-position="left">
          历史审批记录
        </el-divider>
        <el-table v-if="historyList.length > 0" :data="historyList" border stripe size="small">
          <el-table-column label="动作" prop="ActionName" width="140" align="center" show-overflow-tooltip />
          <el-table-column label="审批结果" prop="StatusName" width="110" align="center">
            <template #default="{ row }">
              <el-tag :type="getStatusTagType(row.Status)" size="small">
                {{ row.StatusName }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="审批人" prop="ApproverName" width="110" align="center" show-overflow-tooltip />
          <el-table-column label="审批时间" width="150" align="center">
            <template #default="{ row }">
              {{ row.ApproveTime ? dayjs(row.ApproveTime).format('YYYY-MM-DD HH:mm') : '' }}
            </template>
          </el-table-column>
          <el-table-column label="审批意见" prop="ApproveOpinion" min-width="160" align="left" show-overflow-tooltip />
          <el-table-column label="备注" prop="Remark" min-width="180" align="left" show-overflow-tooltip />
        </el-table>
      </template>
      <template #footer>
        <ElButton size="large" @click="onCancel">
          关闭
        </ElButton>
      </template>
    </el-dialog>
  </div>
</template>