<script setup lang="ts">
import dayjs from 'dayjs'
import api from '@/api'

const props = withDefaults(
  defineProps<{
    width?: string
    dataId: number
  }>(),
  {
    width: '65%',
    dataId: 0,
  },
)

const visible = defineModel<boolean>({
  default: false,
})

const loading = ref(false)
const formData = ref<any>({})
const purchaseList = ref<any[]>([])
const purchaseLoading = ref(false)

function getDataInfo() {
  loading.value = true
  api.get('api/MaterialStock/get/info', { params: { id: props.dataId } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      formData.value = res.Data
      loadPurchaseList()
    }
  })
}

function loadPurchaseList() {
  purchaseLoading.value = true
  const body: any = {}
  if (formData.value.MaterialInfoId && formData.value.MaterialInfoId > 0) {
    body.MaterialInfoId = formData.value.MaterialInfoId
  }
  else {
    body.Name = formData.value.Name
    body.Spec = formData.value.Spec
  }
  api.post('api/PurchaseRequest/get/listbymaterial', body).then((res: any) => {
    purchaseLoading.value = false
    if (res.Succeeded) {
      purchaseList.value = res.Data || []
    }
  }).catch(() => {
    purchaseLoading.value = false
  })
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
    <el-dialog v-model="visible" title="原料库存详情" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <el-form v-loading="loading" label-width="100px" label-suffix="：" class="form-edit">
          <el-row>
            <el-col :span="12">
              <el-form-item label="原料名称">
                <span>{{ formData.Name }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="原料编号">
                <span>{{ formData.Code }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="原料分类">
                <span>{{ formData.CategoryName }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="规格型号">
                <span>{{ formData.Spec }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="数量">
                <span>{{ formData.Quantity?.toFixed(2) ?? '0.00' }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="单位">
                <span>{{ formData.Unit }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="品牌">
                <span>{{ formData.Brand }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="进货价">
                <span>¥{{ formData.PurchasePrice?.toFixed(2) }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="状态">
                <el-tag :type="formData.Status ? 'success' : 'info'">
                  {{ formData.Status ? '启用' : '禁用' }}
                </el-tag>
              </el-form-item>
            </el-col>
            <el-col :span="8">
              <el-form-item label="金额">
                <span class="font-bold text-orange-500">¥{{ ((formData.Quantity ?? 0) * (formData.PurchasePrice ?? 0)).toFixed(2) }}</span>
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="备注">
                <span>{{ formData.Remark }}</span>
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

        <el-divider content-position="left">
          关联采购申请记录
        </el-divider>

        <el-table v-loading="purchaseLoading" :data="purchaseList" stripe border height="280">
          <el-table-column label="申请编号" prop="Code" min-width="140" align="center" show-overflow-tooltip />
          <el-table-column label="标题" prop="Title" min-width="160" align="center" show-overflow-tooltip />
          <el-table-column label="型号规格" prop="Spec" width="120" align="center" show-overflow-tooltip />
          <el-table-column label="采购数量" prop="Quantity" width="100" align="center">
            <template #default="{ row }">
              {{ row.Quantity?.toFixed(2) }}
            </template>
          </el-table-column>
          <el-table-column label="单位" prop="Unit" width="70" align="center" />
          <el-table-column label="供应商" prop="SupplierName" min-width="130" align="center" show-overflow-tooltip />
          <el-table-column label="申请人" prop="ApplicantName" width="90" align="center" />
          <el-table-column label="审批时间" prop="ApproveTime" width="130" align="center">
            <template #default="{ row }">
              {{ row.ApproveTime ? dayjs(row.ApproveTime).format('YYYY-MM-DD HH:mm') : '' }}
            </template>
          </el-table-column>
          <template #empty>
            <el-empty description="暂无关联的采购申请记录" :image-size="70" />
          </template>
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