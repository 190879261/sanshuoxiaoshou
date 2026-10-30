<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'
import { TreeEleProps } from '@/utils/const'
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
  Name: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Value: [
    { required: true, message: '请输入', trigger: 'blur' },
  ],
  Remark: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 200, message: '长度范围在1-200之间' },
  ],
})
// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/Contract/get/info', { params: { id: props.dataId } }).then((res: any) => {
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
      api.post(`api/Contract/${urlAction}`, postData).then((res: any) => {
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
  api.get('api/Tree/get/tree', { params: { search: '' } }).then((res: any) => {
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
      formRef.value?.clearValidate('CategoryId')
    }
  }
}

// -------- 树形select end ----------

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
    <el-dialog v-model="visible" :title="dataId ? '编辑客户' : '新增客户'" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <el-form ref="formMain" :model="formData" :rules="rules" label-width="110px" label-suffix="：" class="form-edit dialog-border">
          <el-row>
            <el-col :span="24">
              <el-form-item label="所属分类" prop="CategoryId">
                <el-tree-select ref="treeSelectRef" v-model="formData.CategoryId" :data="treeListData" node-key="Id" :default-expand-all="true" :props="TreeEleProps" placeholder="请选择" :check-strictly="true" size="large" @change="onTreeChange" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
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
              <el-form-item label="标题" prop="Name">
                <el-input v-model="formData.Name" type="text" size="large" clearable placeholder="请输入" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="状态">
                <el-switch v-model="formData.Status" inline-prompt size="large" />
              </el-form-item>
            </el-col>
            <el-col :span="24">
              <el-form-item label="备注" prop="Remark">
                <el-input v-model="formData.Remark" type="textarea" :autosize="{ minRows: 3, maxRows: 5 }" maxlength="200" show-word-limit clearable placeholder="请输入" />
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
