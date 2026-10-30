<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'
import { getEnumOptions } from '@/utils/common'
import { RegEx_CellPhone, TreeEleProps } from '@/utils/const'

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

const myOptions = ref({
  levelOptions: [] as any,
  jobOptions: [] as any,
})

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
  LevelName: [{ required: true, message: '请选择', trigger: 'blur' }],
  ContactName: [
    { required: false, message: '请输入联系人', trigger: 'blur' },
    { max: 50, message: '长度不能超过50个字符', trigger: 'blur' },
  ],
  ContactPhone: [
    { required: false, message: '请输入联系电话', trigger: 'blur' },
    { pattern: RegEx_CellPhone, message: '请输入正确的手机号码', trigger: 'blur' },
  ],
  ContactDuty: [
    { required: false, message: '请输入职务', trigger: 'blur' },
    { max: 50, message: '长度不能超过50个字符', trigger: 'blur' },
  ],
  Address: [
    { required: false, message: '请输入地址', trigger: 'blur' },
    { max: 200, message: '长度不能超过200个字符', trigger: 'blur' },
  ],
  Phone: [
    { required: false, message: '请输入电话', trigger: 'blur' },
    { max: 20, message: '长度不能超过20个字符', trigger: 'blur' },
  ],
  BusinessContent: [
    { required: false, message: '请输入经营内容', trigger: 'blur' },
    { max: 1000, message: '长度不能超过1000个字符', trigger: 'blur' },
  ],
  Wechat: [
    { required: false, message: '请输入微信号', trigger: 'blur' },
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
  api.get('api/CustomerInfo/get/info', { params: { id: props.dataId } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      if (props.dataId < 1) {
        delete res.Data.CategoryId
      }
      formData.value = res.Data
      myOptions.value.levelOptions = getEnumOptions(res.Extras.Enums, 'customer_level')
      myOptions.value.jobOptions = getEnumOptions(res.Extras.Enums, 'customer_job')
    }
  })
}

// 提交
const onSubmit = useDebounceFn(() => {
  const urlAction = formData.value.Id > 0 ? 'edit' : 'add'
  formRef.value?.validate((valid) => {
    if (valid) {
      const postData = { ...formData.value }
      api.post(`api/CustomerInfo/${urlAction}`, postData).then((res: any) => {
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
  api.get('api/CustomerCategory/get/tree', { params: { search: '' } }).then((res: any) => {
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
            <el-col :span="12">
              <el-form-item label="客户名称" prop="Name">
                <el-input v-model="formData.Name" type="text" size="large" clearable placeholder="请输入名称" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="所属分类" prop="CategoryId">
                <el-tree-select ref="treeSelectRef" v-model="formData.CategoryId" :data="treeListData" node-key="Id" :default-expand-all="true" :props="TreeEleProps" placeholder="请选择" :check-strictly="true" size="large" @change="onTreeChange" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="客户等级" prop="LevelName">
                <el-select v-model="formData.LevelName" filterable allow-create default-first-option size="large" placeholder="请选择或输入">
                  <el-option v-for="item in myOptions.levelOptions" :key="item.Value" :label="item.Label" :value="item.Value" />
                </el-select>
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="联系人" prop="ContactName">
                <el-input v-model="formData.ContactName" type="text" size="large" clearable placeholder="请输入联系人" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="联系电话" prop="ContactPhone">
                <el-input v-model="formData.ContactPhone" type="text" maxlength="11" size="large" clearable placeholder="请输入联系电话" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="职务" prop="ContactDuty">
                <!-- <el-input v-model="formData.ContactDuty" type="text" size="large" clearable placeholder="请输入职务" /> -->
                <el-select v-model="formData.ContactDuty" filterable allow-create default-first-option size="large" placeholder="请选择或输入">
                  <el-option v-for="item in myOptions.jobOptions" :key="item.Value" :label="item.Label" :value="item.Value" />
                </el-select>
              </el-form-item>
            </el-col>

            <el-col :span="24">
              <el-form-item label="地址" prop="Address">
                <el-input v-model="formData.Address" size="large" type="text" clearable placeholder="请输入地址" />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="电话" prop="Phone">
                <el-input v-model="formData.Phone" type="text" size="large" clearable placeholder="请输入电话" />
              </el-form-item>
            </el-col>

            <el-col :span="12">
              <el-form-item label="微信" prop="Wechat">
                <el-input v-model="formData.Wechat" type="text" size="large" clearable placeholder="请输入微信号" />
              </el-form-item>
            </el-col>

            <el-col :span="24">
              <el-form-item label="经营内容" prop="BusinessContent">
                <el-input v-model="formData.BusinessContent" type="textarea" :autosize="{ minRows: 3, maxRows: 5 }" maxlength="1000" show-word-limit clearable placeholder="请输入经营内容" />
              </el-form-item>
            </el-col>

            <el-col :span="24">
              <el-form-item label="状态" prop="Status">
                <el-switch v-model="formData.Status" inline-prompt size="large" active-text="启用" inactive-text="禁用" />
              </el-form-item>
            </el-col>

            <el-col :span="24">
              <el-form-item label="备注" prop="Remark">
                <el-input v-model="formData.Remark" type="textarea" :autosize="{ minRows: 3, maxRows: 5 }" maxlength="200" show-word-limit clearable placeholder="请输入" />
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
