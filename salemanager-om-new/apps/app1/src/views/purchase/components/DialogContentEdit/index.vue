<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'

const props = withDefaults(
  defineProps<{
    width?: string
    dataId: number
  }>(),
  {
    width: '45%',
    dataId: 0,
  },
)

const emits = defineEmits<{
  ok: []
}>()
const visible = defineModel<boolean>({
  default: false,
})

const loading = ref(false)
const formRef = useTemplateRef<FormInstance>('formMain')
const formData = ref<any>({})

// 采购方式选项
const purchaseMethodOptions = [
  { label: '自采', value: 1 },
  { label: '供应', value: 2 },
]

// 供应商列表
const supplierList = ref<any[]>([])

const rules = ref<FormRules>({
  Title: [
    { required: true, message: '请输入标题', trigger: 'blur' },
    { min: 1, max: 200, message: '长度范围在1-200之间', trigger: 'blur' },
  ],
  Budget: [
    { required: true, message: '请输入采购预算', trigger: 'blur' },
  ],
  PurchaseMethod: [
    { required: true, message: '请选择采购方式', trigger: 'change' },
  ],
  SupplierId: [
    { required: true, message: '请选择供应商', trigger: 'change' },
  ],
  Remark: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 500, message: '长度范围在1-500之间' },
  ],
})

// 获取供应商列表
function getSupplierList() {
  api.post('api/SupplierInfo/get/pagelist', {
    PageInfo: {
      PageIndex: 1,
      PageSize: 1000,
    },
  }).then((res: any) => {
    if (res.Succeeded) {
      supplierList.value = res.Data.Items || []
    }
  })
}

// 获取详情
function getDataInfo() {
  if (props.dataId < 1) {
    // 新增时设置默认值
    formData.value = {
      PurchaseMethod: 1,
      Status: 1,
    }
    return
  }
  loading.value = true
  api.get('api/PurchaseRequest/get/info', { params: { id: props.dataId } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      formData.value = res.Data
    }
  })
}

// 提交
const onSubmit = useDebounceFn(() => {
  const urlAction = formData.value.Id > 0 ? 'edit' : 'add'
  formRef.value?.validate((valid) => {
    if (valid) {
      const postData = { ...formData.value }
      // 处理供应商名称
      if (postData.SupplierId) {
        const supplier = supplierList.value.find(item => item.Id === postData.SupplierId)
        if (supplier) {
          postData.SupplierName = supplier.Name
        }
      }
      api.post(`api/PurchaseRequest/${urlAction}`, postData).then((res: any) => {
        if (res.Succeeded) {
          useFaToast().success(res.Data)
          emits('ok')
          onCancel()
        }
        else {
          useFaToast().error(res.Data)
        }
      })
    }
    else {
      useFaToast().warning('内容填写有误')
    }
  })
}, 300)

function onCancel() {
  visible.value = false
}

onMounted(() => {
  getSupplierList()
  getDataInfo()
})
</script>

<template>
  <div>
    <el-dialog v-model="visible" :title="dataId ? '编辑采购申请' : '新增采购申请'" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <el-form ref="formMain" :model="formData" :rules="rules" label-width="120px" label-suffix="：" class="form-edit">
          <el-row>
            <el-col :span="24">
              <el-form-item label="标题" prop="Title">
                <el-input v-model="formData.Title" type="text" size="large" clearable placeholder="请输入标题" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="采购预算" prop="Budget">
                <el-input-number v-model="formData.Budget" :precision="2" :min="0" :max="999999999" size="large" controls-position="right" placeholder="请输入采购预算（元）" style="width: 100%" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="采购方式" prop="PurchaseMethod">
                <el-select v-model="formData.PurchaseMethod" size="large" placeholder="请选择采购方式" style="width: 100%">
                  <el-option v-for="item in purchaseMethodOptions" :key="item.value" :label="item.label" :value="item.value" />
                </el-select>
              </el-form-item>
            </el-col>

            <el-col :span="24">
              <el-form-item label="供应商" prop="SupplierId">
                <el-select v-model="formData.SupplierId" size="large" filterable placeholder="请选择供应商" style="width: 100%">
                  <el-option v-for="item in supplierList" :key="item.Id" :label="item.Name" :value="item.Id" />
                </el-select>
              </el-form-item>
            </el-col>

            <el-col :span="24">
              <el-form-item label="备注" prop="Remark">
                <el-input v-model="formData.Remark" type="textarea" :autosize="{ minRows: 3, maxRows: 5 }" maxlength="500" show-word-limit clearable placeholder="请输入备注" />
              </el-form-item>
            </el-col>
          </el-row>
        </el-form>
      </template>
      <template #footer>
        <ElButton size="large" @click="onCancel">
          取消
        </ElButton>
        <ElButton type="primary" size="large" @click="onSubmit">
          确定
        </ElButton>
      </template>
    </el-dialog>
  </div>
</template>
