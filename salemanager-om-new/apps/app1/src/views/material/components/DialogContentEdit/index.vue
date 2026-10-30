<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'
import { RegEx_Money } from '@/utils/const.ts'
import ChooseTreeSingle from '../ChooseTreeSingle/index.vue'

const props = withDefaults(
  defineProps<{
    width?: string
    dataId: number
    defaultCategoryId?: number
  }>(),
  {
    width: '40%',
    // dataId: 0,
    defaultCategoryId: 0,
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

const rules = ref<FormRules>({
  CategoryId: [{ required: true, message: '请选择', trigger: 'blur' }],
  CategoryName: [{ required: true, message: '请选择', trigger: 'blur' }],
  Code: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Name: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Unit: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Spec: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Brand: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  PurchasePrice: [
    { required: true, message: '请输入进货价格', trigger: 'blur' },
    { pattern: RegEx_Money, message: '请输入正确的价格', trigger: 'blur' },
  ],
  WholesalePrice: [
    { required: true, message: '请输入批发价', trigger: 'blur' },
    { pattern: RegEx_Money, message: '请输入正确的价格', trigger: 'blur' },
  ],
  RetailPrice: [
    { required: true, message: '请输入零售价', trigger: 'blur' },
    { pattern: RegEx_Money, message: '请输入正确的价格', trigger: 'blur' },
  ],
  TechParam: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 1000, message: '长度范围在1-1000之间' },
  ],
  Remark: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 200, message: '长度范围在1-200之间' },
  ],
})
// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/MaterialInfo/get/info', { params: { id: props.dataId } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      if (props.dataId < 1) {
        delete res.Data.CategoryId
      }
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
      api.post(`api/MaterialInfo/${urlAction}`, postData).then((res: any) => {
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

// --------选择分类 Dialog----------

const chooseTreeOption = ref({
  visible: false,
  defaultCheckId: 31,
})

function onPick(data: any) {
  if (data) {
    console.warn('选择的分类', data)
    formData.value.CategoryId = data.Id
    formData.value.CategoryName = data.Name
    formRef.value?.clearValidate('CategoryName')
  }
}

function openChoice() {
  // chooseTreeOption.value.defaultCheckId = id
  chooseTreeOption.value.visible = true
}

// --------选择分类 Dialog 结束----------

// -------- 输入 自动远程搜索 ----------

async function querySearchFetch(queryString: string, cb: any) {
  // if (!queryString) {
  //   cb([])
  //   return
  // }

  const pageQuery = {
    PageInfo: {
      PageIndex: 1,
      PageSize: 20,
      OrderBy: 'Id DESC',
    },
    Name: queryString,
  }
  api.post('api/SupplierInfo/get/pagelist', pageQuery).then((res: any) => {
    if (res.Succeeded) {
      const result = res.Data.Items.map((item: any) => ({
        value: item.Name,
        id: item.Id,
      }))
      cb(result)
    }
    else {
      cb([])
    }
  })
}
function handleSelectAuto(item: any) {
  formData.value.SupplierId = item.id
  formData.value.SupplierName = item.value
}

function clearSelectAuto() {
  delete formData.value.SupplierId
  delete formData.value.SupplierName
}

// -------- 输入 自动远程搜索 end ----------

function onCancel() {
  visible.value = false
}

onMounted(() => {
  getDataInfo()
})
</script>

<template>
  <div>
    <el-dialog v-model="visible" :title="dataId ? '编辑原料' : '新增原料'" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <el-form ref="formMain" :model="formData" :rules="rules" label-width="110px" label-suffix="：" class="form-edit dialog-border">
          <el-row>
            <el-col :span="12">
              <el-form-item label="产品名称" prop="Name">
                <el-input v-model="formData.Name" type="text" size="large" clearable placeholder="请输入" />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="所属分类" prop="CategoryName">
                <el-input v-model="formData.CategoryName" size="large" readonly placeholder="请选择">
                  <template #append>
                    <el-button @click="openChoice">
                      <template #icon>
                        <FaIcon name="i-ep:search" />
                      </template>
                    </el-button>
                  </template>
                </el-input>
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="规格型号" prop="Spec">
                <el-input v-model="formData.Spec" size="large" placeholder="请输入规格型号" />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="单位" prop="Unit">
                <el-input v-model="formData.Unit" size="large" placeholder="请输入单位" />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="品牌" prop="Brand">
                <el-input v-model="formData.Brand" size="large" placeholder="请输入品牌" />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="供应商" prop="SupplierName">
                <el-autocomplete
                  v-model="formData.SupplierName"
                  :fetch-suggestions="querySearchFetch"
                  :trigger-on-focus="true"
                  clearable
                  size="large"
                  placeholder="请输入供应商名称"
                  @select="handleSelectAuto"
                  @clear="clearSelectAuto"
                />
              </el-form-item>
            </el-col>

            <el-col :span="24">
              <el-form-item label="技术参数" prop="TechParam">
                <el-input v-model="formData.TechParam" type="textarea" :autosize="{ minRows: 2, maxRows: 5 }" maxlength="1000" show-word-limit clearable placeholder="请输入" />
              </el-form-item>
            </el-col>

            <el-col :span="8">
              <el-form-item label="进货价格" prop="PurchasePrice">
                <el-input v-model="formData.PurchasePrice" size="large" placeholder="请输入进货价格" />
              </el-form-item>
            </el-col>

            <!-- 批发价 -->
            <el-col :span="8">
              <el-form-item label="批发价" prop="WholesalePrice">
                <el-input v-model="formData.WholesalePrice" size="large" placeholder="请输入批发价" />
              </el-form-item>
            </el-col>

            <!-- 零售价 -->
            <el-col :span="8">
              <el-form-item label="零售价" prop="RetailPrice">
                <el-input v-model="formData.RetailPrice" size="large" placeholder="请输入零售价" />
              </el-form-item>
            </el-col>

            <!-- <el-col :span="12">
              <el-form-item label="状态">
                <el-switch v-model="formData.Status" inline-prompt size="large" />
              </el-form-item>
            </el-col> -->
            <el-col :span="24">
              <el-form-item label="备注" prop="Remark">
                <el-input v-model="formData.Remark" type="textarea" :autosize="{ minRows: 3, maxRows: 5 }" maxlength="200" show-word-limit clearable placeholder="请输入" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="附件图片">
                <ImagesUpload v-model:files="formData.AttachList" tag="material" />
              </el-form-item>
            </el-col>
          </el-row>
        </el-form>
        <ChooseTreeSingle v-if="chooseTreeOption.visible" v-model="chooseTreeOption.visible" :default-check-id="chooseTreeOption.defaultCheckId" @pick="onPick" />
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
