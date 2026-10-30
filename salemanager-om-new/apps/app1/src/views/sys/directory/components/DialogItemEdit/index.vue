<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'
import { TreeEleProps } from '@/utils/const'

const props = withDefaults(
  defineProps<{
    width?: string
    dataId: number
    defaultCategoryId?: number
  }>(),
  {
    width: '20%',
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
  Name: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Value: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 20, message: '长度范围在1-20之间' },
  ],
})

// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/SysDirectoryItem/get/info', { params: { id: props.dataId } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      if (props.dataId < 1) {
        res.Data.CategoryId = props.defaultCategoryId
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
      api.post(`api/SysDirectoryItem/${urlAction}`, postData).then((res: any) => {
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
      // console.log(node.data)
      // formData.value.ParentName = node.data.Name
    }
  }
}

// -------- 树形select end ----------

// 名称改变
function onNameChange(val: any) {
  formData.value.Value = val
}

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
    <el-dialog v-model="visible" :title="dataId ? '编辑字典项' : '新增字典项'" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <el-form ref="formMain" :model="formData" :rules="rules" label-width="110px" label-suffix="：" class="form-edit dialog-border">
          <el-row>
            <el-col :span="24">
              <el-form-item label="所属字典" prop="CategoryId">
                <el-tree-select ref="treeSelectRef" v-model="formData.CategoryId" :data="treeListData" node-key="Id" :default-expand-all="true" :props="TreeEleProps" placeholder="请选择父级字典，默认为根字典" :check-strictly="true" size="large" @change="onTreeChange" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="字典项名称" prop="Name">
                <el-input v-model="formData.Name" type="text" size="large" clearable placeholder="请输入" @change="onNameChange" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="字典项键值" prop="Value">
                <el-input v-model="formData.Value" type="text" size="large" clearable placeholder="请输入" />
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
