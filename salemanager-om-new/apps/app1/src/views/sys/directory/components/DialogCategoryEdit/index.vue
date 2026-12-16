<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'
import { TreeEleProps } from '@/utils/const'

const props = withDefaults(
  defineProps<{
    width?: string
    dataId: number
    defaultPId?: number
    defaultPName?: string
  }>(),
  {
    width: '20%',
    // dataId: 0,
    defaultPId: 0,
    defaultPName: '',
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

function validateCode(_rule: any, value: any, callback: any) {
  api.get('/api/SysDirectoryCategory/check/code', { params: { id: formData.value.Id, code: value } })
    .then((res: any) => {
      if (res.Data) {
        callback(new Error('该编码已存在'))
      }
      else {
        callback()
      }
    })
    .catch((err: any) => {
      callback(new Error(err.Data))
    })
}

const rules = ref<FormRules>({
  ParentId: [{ required: false, message: '请选择', trigger: 'blur' }],
  Code: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 30, message: '长度范围在1-30之间' },
    { validator: validateCode, trigger: 'blur' },
  ],
  Name: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  OrderNo: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 100, message: '长度范围在1-100之间' },
  ],
  Remark: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 1000, message: '长度范围在1-1000之间' },
  ],
})

// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/SysDirectoryCategory/get/info', { params: { id: props.dataId } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      formData.value = res.Data
      if (props.dataId < 1) {
        if (props.defaultPId > 0) {
          formData.value.ParentId = props.defaultPId
          formData.value.ParentName = props.defaultPName
        }
        else {
          delete formData.value.ParentId
        }
        getNextOrderNo(props.defaultPId)
      }
      else {
        if (formData.value.ParentId < 1) {
          delete formData.value.ParentId
        }
      }
    }
  })
}

// 获取下一个排序号
function getNextOrderNo(pid: number) {
  api.get('api/SysDirectoryCategory/get/next/orderno', { params: { pid } }).then((res: any) => {
    if (res.Succeeded) {
      formData.value.OrderNo = res.Data
    }
  })
}

// 提交
const onSubmit = useDebounceFn(() => {
  const urlAction = formData.value.Id > 0 ? 'edit' : 'add'
  formRef.value?.validate((valid) => {
    if (valid) {
      const postData = { ...formData.value }
      api.post(`api/SysDirectoryCategory/${urlAction}`, postData).then((res: any) => {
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

// -------- 树形select ----------

const treeSelectRef = ref()
const treeListData = ref<any>([])

function getTreeList() {
  api.get('api/SysDirectoryCategory/get/tree', { params: { search: '' } }).then((res: any) => {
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
      formData.value.ParentName = node.data.Name
      getNextOrderNo(node.data.Id)
    }
  }
}

// -------- 树形select end ----------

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
    <el-dialog v-model="visible" :title="dataId ? '编辑字典' : '新增字典'" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <el-form ref="formMain" :model="formData" :rules="rules" label-width="100px" label-suffix="：" class="form-edit dialog-border">
          <el-row>
            <el-col :span="24">
              <el-form-item label="父级字典" prop="ParentId">
                <el-tree-select ref="treeSelectRef" v-model="formData.ParentId" :data="treeListData" node-key="Id" :default-expand-all="true" :props="TreeEleProps" placeholder="请选择父级字典，默认为根字典" :check-strictly="true" clearable size="large" @change="onTreeChange" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="字典名称" prop="Name">
                <el-input v-model="formData.Name" type="text" size="large" clearable placeholder="请输入" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="字典编码" prop="Code">
                <el-input v-model="formData.Code" type="text" size="large" clearable placeholder="请输入，创建后不可修改" :disabled="formData.Id > 0" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="排序号" prop="OrderNo">
                <el-input v-model="formData.OrderNo" type="text" size="large" clearable placeholder="请输入" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="状态" prop="Status">
                <el-switch v-model="formData.Status" :inline-prompt="true" inactive-text="禁用" active-text="启用" />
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
