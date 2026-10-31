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
    width: '22%',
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
const formData = ref<any>({})

const isSuperRole = computed(() => formData.value.IsSuper === true)

function validateName(_rule: any, value: any, callback: any) {
  api.get('/api/SysRole/check/name', { params: { id: formData.value.Id, name: value } }) // , baseURL: '/mock/'
    .then((res: any) => {
      if (res.Data) {
        callback(new Error('名称已存在'))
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
  Name: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
    { validator: validateName, trigger: 'blur' },
  ],
  Remark: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 200, message: '长度范围在1-200之间' },
  ],
})

onMounted(() => {
  getDataInfo()
})

// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/SysRole/get/info', { params: { id: props.dataId } }).then((res: any) => { // , baseURL: '/mock/'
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
      api.post(`api/SysRole/${urlAction}`, postData).then((res: any) => {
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
    <el-dialog v-model="visible" :title="dataId ? '编辑角色组' : '新增角色组'" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <div class="dialog-border">
          <el-form ref="formMain" :model="formData" :rules="rules" label-width="80px" label-suffix="：" class="form-edit">
            <el-row>
              <el-col :span="24">
                <el-form-item label="标题" prop="Name">
                  <el-input v-model="formData.Name" type="text" size="large" clearable placeholder="请输入" />
                  <el-tag v-if="isSuperRole" type="success" size="small" style="margin-left: 8px;">
                    超级管理员
                  </el-tag>
                </el-form-item>
              </el-col>
              <el-col :span="24">
                <el-form-item label="状态">
                  <el-switch v-model="formData.Status" :disabled="isSuperRole" inline-prompt size="large" />
                </el-form-item>
              </el-col>
              <el-col :span="24">
                <el-form-item label="备注" prop="Remark">
                  <el-input v-model="formData.Remark" type="textarea" :autosize="{ minRows: 3, maxRows: 5 }" maxlength="200" show-word-limit clearable placeholder="请输入" />
                </el-form-item>
              </el-col>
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