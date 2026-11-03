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
    width: '55%',
    dataId: 0,
  },
)

const emits = defineEmits<{
  ok: []
}>()
const visible = defineModel<boolean>({
  default: false,
})

const accountStore = useAppAccountStore()
const isSuperAdmin = computed(() => accountStore.permissions.includes('ALL'))

const loading = ref(false)
const formRef = useTemplateRef<FormInstance>('formMain')
const formData = ref<any>({})

const purchaseMethodOptions = [
  { label: '自采', value: 1 },
  { label: '供应', value: 2 },
]

const supplierList = ref<any[]>([])
const materialInfoList = ref<any[]>([])

const rules = ref<FormRules>({
  Title: [
    { required: true, message: '请输入标题', trigger: 'blur' },
    { min: 1, max: 200, message: '长度范围在1-200之间', trigger: 'blur' },
  ],
  RawCategory: [
    { required: true, message: '请输入原料分类', trigger: 'blur' },
  ],
  Spec: [],
  Quantity: [
    { required: true, message: '请输入采购数量', trigger: 'blur' },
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
})

function getSupplierList() {
  api.post('api/SupplierInfo/get/pagelist', {
    PageInfo: { PageIndex: 1, PageSize: 1000 },
  }).then((res: any) => {
    if (res.Succeeded) {
      supplierList.value = res.Data.Items || []
    }
  })
}

function getMaterialInfoList() {
  api.post('api/MaterialInfo/get/pagelist', {
    PageInfo: { PageIndex: 1, PageSize: 1000 },
  }).then((res: any) => {
    if (res.Succeeded) {
      materialInfoList.value = res.Data.Items || []
    }
  })
}

function getDataInfo() {
  if (props.dataId < 1) {
    formData.value = {
      PurchaseMethod: 1,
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

const onSubmit = useDebounceFn(() => {
  formRef.value?.validate((valid) => {
    if (valid) {
      const urlAction = formData.value.Id > 0 ? 'edit' : 'add'
      const postData = { ...formData.value }
      if (postData.SupplierId) {
        const supplier = supplierList.value.find(item => item.Id === postData.SupplierId)
        if (supplier) postData.SupplierName = supplier.Name
      }
      if (postData.MaterialInfoId) {
        const mat = materialInfoList.value.find(item => item.Id === postData.MaterialInfoId)
        if (mat) {
          if (!postData.Title) postData.Title = mat.Name
          if (!postData.RawCategory) postData.RawCategory = mat.CategoryName
          if (!postData.RawCode) postData.RawCode = mat.Code
          if (!postData.Spec) postData.Spec = mat.Spec
          if (!postData.Unit) postData.Unit = mat.Unit
        }
      }
      if (!postData.Id) {
        postData.Status = isSuperAdmin ? 2 : 1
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

function onMaterialInfoChange(val: number) {
  if (val) {
    const mat = materialInfoList.value.find(item => item.Id === val)
    if (mat) {
      formData.value.Title = mat.Name
      formData.value.RawCategory = mat.CategoryName
      formData.value.RawCode = mat.Code
      formData.value.Spec = mat.Spec
      formData.value.Unit = mat.Unit
    }
  }
}

function onCancel() {
  visible.value = false
}

onMounted(() => {
  getSupplierList()
  getMaterialInfoList()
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
              <el-form-item label="申请编号">
                <el-input v-model="formData.Code" disabled placeholder="系统自动生成" />
              </el-form-item>
            </el-col>

            <el-col :span="24">
              <el-form-item label="标题" prop="Title">
                <el-input v-model="formData.Title" type="text" size="large" clearable placeholder="请输入标题" />
              </el-form-item>
            </el-col>

            <el-col :span="24">
              <el-form-item label="关联原料">
                <el-select v-model="formData.MaterialInfoId" size="large" filterable clearable placeholder="可选，选择后自动填充分类/规格/单位" style="width: 100%" @change="onMaterialInfoChange">
                  <el-option v-for="item in materialInfoList" :key="item.Id" :label="item.Name + (item.Spec ? ' (' + item.Spec + ')' : '')" :value="item.Id" />
                </el-select>
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="原料分类" prop="RawCategory">
                <el-input v-model="formData.RawCategory" type="text" size="large" clearable placeholder="请输入原料分类" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="原料编号">
                <el-input v-model="formData.RawCode" type="text" size="large" clearable placeholder="可选，关联原料后自动填充" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="型号规格" prop="Spec">
                <el-input v-model="formData.Spec" type="text" size="large" clearable placeholder="请输入型号规格" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="采购数量" prop="Quantity">
                <el-input-number v-model="formData.Quantity" :precision="2" :min="0" :max="999999999" size="large" controls-position="right" placeholder="请输入采购数量" style="width: 100%" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="单位">
                <el-input v-model="formData.Unit" type="text" size="large" clearable placeholder="如：个/箱/kg" />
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

            <el-col :span="12">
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
        <ElButton v-if="isSuperAdmin" type="success" size="large" @click="onSubmit">
          提交
        </ElButton>
        <ElButton v-else type="primary" size="large" @click="onSubmit">
          提交审批
        </ElButton>
      </template>
    </el-dialog>
  </div>
</template>