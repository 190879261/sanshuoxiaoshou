<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'
import { TreeEleProps } from '@/utils/const'
import EditItem from '../EditItem/index.vue'

const props = withDefaults(
  defineProps<{
    width?: string
    dataId: number
    defaultCategoryId?: number
  }>(),
  {
    width: '80%',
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
const formItemRef = useTemplateRef('dyItemComRef')
const formData = ref<any>({})

const rules = ref<FormRules>({
  CategoryId: [{ required: true, message: '请选择', trigger: 'blur' }],
  CategoryName: [{ required: true, message: '请选择', trigger: 'blur' }],
  Code: [
    { required: true, message: '请输入编号', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间', trigger: 'blur' },
  ],
  Name: [
    { required: true, message: '请输入名称', trigger: 'blur' },
    { min: 1, max: 200, message: '长度范围在1-200之间', trigger: 'blur' },
  ],
  Spec: [
    { required: false, message: '请输入', trigger: 'blur' },
    { max: 50, message: '长度不能超过50个字符', trigger: 'blur' },
  ],
  Remark: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 200, message: '长度范围在1-200之间' },
  ],
})
// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/ProductInfo/get/info', { params: { id: props.dataId } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      if (props.dataId < 1) {
        delete res.Data.CategoryId
        delete res.Data.TotalPrice
      }
      formData.value = res.Data
    }
  })
}

// 提交
const onSubmit = useDebounceFn(() => {
  const urlAction = formData.value.Id > 0 ? 'edit' : 'add'
  formItemRef.value?.dyItemFormValide().then(() => {
    formRef.value?.validate((valid) => {
      if (valid) {
        const postData = { ...formData.value }
        api.post(`api/ProductInfo/${urlAction}`, postData).then((res: any) => {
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
  })
}, 300)

// -------- 树形select ----------

const treeSelectRef = ref()
const treeListData = ref<any>([])

function getTreeList() {
  api.get('api/ProductCategory/get/tree', { params: { search: '' } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      res.Data ??= []
      treeListData.value = res.Data
    }
  })
}

function onTreeChange(val: any) {
  if (val && treeSelectRef.value) {
    const node = treeSelectRef.value.getNode(val)
    if (node) {
      formData.value.CategoryId = node.data.Id
      formData.value.CategoryName = node.data.Name
      // formData.value.ParentName = node.data.Name
      formRef.value?.clearValidate('CategoryId')
    }
  }
}

// -------- 树形select end ----------

// --------动态表格form----------

function onCalc(val: any) {
  formData.value.TotalPrice = val
}

// --------动态表格form 结束----------

function onCancel() {
  visible.value = false
}

onMounted(() => {
  getTreeList()
  getDataInfo()
})
</script>

<template>
  <div>
    <el-dialog v-model="visible" :title="dataId ? '编辑产品' : '添加产品'" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <el-form ref="formMain" :model="formData" :rules="rules" label-width="110px" label-suffix="：" class="form-edit dialog-border">
          <el-row>
            <el-col :span="8">
              <el-form-item label="产品名称" prop="Name">
                <el-input v-model="formData.Name" type="text" size="large" clearable placeholder="请输入名称" />
              </el-form-item>
            </el-col>

            <el-col :span="8">
              <el-form-item label="规格型号" prop="Spec">
                <el-input v-model="formData.Spec" type="text" size="large" clearable placeholder="请输入规格型号" />
              </el-form-item>
            </el-col>

            <el-col :span="8">
              <el-form-item label="所属分类" prop="CategoryId">
                <el-tree-select ref="treeSelectRef" v-model="formData.CategoryId" :data="treeListData" node-key="Id" :default-expand-all="true" :props="TreeEleProps" placeholder="请选择" :check-strictly="true" size="large" @change="onTreeChange" />
              </el-form-item>
            </el-col>

            <el-col :span="24">
              <FaPageMain title="产品明细">
                <EditItem ref="dyItemComRef" v-model="formData.ItemList" v-model:data-Id="formData.Id" @calc="onCalc" />
              </FaPageMain>
            </el-col>

            <el-col :span="12">
              <el-form-item label="总计" prop="TotalPrice">
                <el-input v-model="formData.TotalPrice" type="text" size="large" placeholder="自动计算" disabled>
                  <template #prefix>
                    ￥
                  </template>
                </el-input>
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="备注" prop="Remark">
                <el-input v-model="formData.Remark" type="textarea" :autosize="{ minRows: 2, maxRows: 3 }" maxlength="200" show-word-limit clearable placeholder="请输入" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="图片">
                <ImagesUpload v-model:files="formData.AttachList" tag="material" />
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
