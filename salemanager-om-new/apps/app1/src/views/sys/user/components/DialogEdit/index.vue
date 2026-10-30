<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'
import { RegEx_CellPhone } from '@/utils/const'

const props = withDefaults(
  defineProps<{
    width?: string
    dataId: number
  }>(),
  {
    width: '28%',
    // dataId: 0,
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
const formData = ref<any>({
})

const roleDataList = ref<any[]>([])
function getRoleList() {
  api.post('/api/SysRole/get/pagelist', {
    PageInfo: {
      PageIndex: 1,
      PageSize: 200,
      OrderBy: 'Id DESC',
    },
  }) // , { baseURL: '/mock/' }
    .then((res: any) => {
      if (res.Succeeded) {
        roleDataList.value = res.Data.Items
      }
    })
}

function validateCellphone(_rule: any, value: any, callback: any) {
  api.get('/api/SysUser/check/cellphone', { params: { id: formData.value.Id, cellPhone: value } }) // , baseURL: '/mock/'
    .then((res: any) => {
      if (res.Data) {
        callback(new Error('号码已存在'))
      }
      else {
        callback()
      }
    })
    .catch((err: any) => {
      callback(new Error(err.Data))
    })
}

function validatePassword2(_rule: any, value: any, callback: any) {
  if (value) {
    if (value !== formData.value.Password) {
      callback(new Error('两次密码输入不一致'))
      return
    }
  }
  else {
    callback(new Error('请输入'))
    return
  }
  callback()
}

const rules = ref<FormRules>({
  // SysOrgName: [{ required: true, message: '请选择', trigger: 'blur' }],
  AvatarPath: [{ required: false, message: '请上传', trigger: 'blur' }],
  RoleIdArray: [{ required: true, message: '请选择所属角色组', trigger: 'blur' }],
  UserName: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 20, message: '长度范围在1-20之间' },
  ],
  CellPhone: [
    { required: true, message: '请输入', trigger: 'blur' },
    { pattern: RegEx_CellPhone, message: '手机号格式不正确' },
    { validator: validateCellphone, trigger: 'blur' },
  ],
  LoginName: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Password: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Password2: [{ required: true, validator: validatePassword2 }],
})

onMounted(() => {
  getRoleList()
  getDataInfo()
})

// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/SysUser/get/info', { params: { id: props.dataId } }).then((res: any) => { // , baseURL: '/mock/'
    loading.value = false
    if (res.Succeeded) {
      formData.value = res.Data
      if (props.dataId > 0) {
        formData.value.Password2 = res.Data.Password
      }
    }
  })
}

// 提交
const onSubmit = useDebounceFn(() => {
  const urlAction = formData.value.Id > 0 ? 'edit' : 'add'
  formRef.value?.validate((valid) => {
    if (valid) {
      const postData = { ...formData.value }
      postData.RoleIds = postData.RoleIdArray.join(',')
      api.post(`api/SysUser/${urlAction}`, postData).then((res: any) => {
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
</script>

<template>
  <div>
    <el-dialog v-model="visible" :title="dataId ? '编辑' : '新增'" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <div class="dialog-border">
          <el-form ref="formMain" :model="formData" :rules="rules" label-width="110px" label-suffix="：" class="form-edit">
            <el-row>
              <el-col :span="24">
                <el-form-item label="所属角色组" prop="RoleIdArray">
                  <el-select v-model="formData.RoleIdArray" multiple size="large" placeholder="请选择">
                    <el-option v-for="item in roleDataList" :key="item.Id" :label="item.Name" :value="item.Id" />
                  </el-select>
                </el-form-item>
              </el-col>
              <el-col :span="12">
                <el-form-item label="手机号" prop="CellPhone">
                  <el-input
                    v-model="formData.CellPhone" maxlength="11" type="text" size="large" clearable
                    placeholder="请输入"
                  />
                </el-form-item>
              </el-col>
              <el-col :span="12">
                <el-form-item label="用户名" prop="UserName">
                  <el-input v-model="formData.UserName" type="text" size="large" clearable placeholder="请输入" />
                </el-form-item>
              </el-col>
              <el-col :span="12">
                <el-form-item label="密码" prop="Password">
                  <el-input v-model="formData.Password" type="password" size="large" clearable placeholder="请输入" />
                </el-form-item>
              </el-col>
              <el-col :span="12">
                <el-form-item label="确认密码" prop="Password2">
                  <el-input v-model="formData.Password2" type="password" size="large" clearable placeholder="请输入" />
                </el-form-item>
              </el-col>
              <!-- <el-col :span="24">
                  <el-form-item label="备注" prop="Remark">
                    <el-input
                      v-model="formData.Remark" type="textarea" :autosize="{ minRows: 3, maxRows: 5 }"
                      maxlength="200" show-word-limit clearable placeholder="请输入"
                    />
                  </el-form-item>
                </el-col>  -->
            </el-row>
          </el-form>
        </div>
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
