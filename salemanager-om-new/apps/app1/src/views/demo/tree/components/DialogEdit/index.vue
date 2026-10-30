<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'
import ChooseSingle from '../ChooseSingle/index.vue'

const props = withDefaults(
  defineProps<{
    width?: string
    dataId: number
    defaultPId?: number
    defaultPName?: string
  }>(),
  {
    width: '40%',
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
const formData = ref<any>({
  Parent: {
    Name: '',
  },
})

const rules = ref<FormRules>({
  Code: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 20, message: '长度范围在1-20之间' },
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
    { min: 1, max: 200, message: '长度范围在1-1000之间' },
  ],
})

onMounted(() => {
  getDataInfo()
})

// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/Tree/get/info', { params: { id: props.dataId } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      formData.value = res.Data
      if (props.dataId < 1) {
        formData.value.ParentId = props.defaultPId
        formData.value.ParentName = props.defaultPName
        getNextOrderNo(props.defaultPId)
      }
    }
  })
}

// 获取下一个排序号
function getNextOrderNo(pid: number) {
  api.get('api/Tree/get/next/orderno', { params: { pid } }).then((res: any) => {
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
      api.post(`api/Tree/${urlAction}`, postData).then((res: any) => {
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

// --------选择父级Dialog----------

const chooseOption = ref({
  visible: false,
  defaultCheckId: 31,
})

function onPick(data: any) {
  if (data) {
    if (formData.value.Id > 0) {
      if (data.Id === formData.value.Id) {
        useFaToast().warning('不能设置自己为上级单位')
        return
      }
    }
    formData.value.ParentId = data.Id
    formData.value.ParentName = data.Name
    getNextOrderNo(data.Id)
  }
}

function openChoice() {
  // chooseOption.value.defaultCheckId = id
  chooseOption.value.visible = true
}

// --------选择父级Dialog 结束----------

function onCancel() {
  visible.value = false
}
</script>

<template>
  <div>
    <el-dialog v-model="visible" :title="dataId ? '编辑' : '新增'" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <el-form ref="formMain" :model="formData" :rules="rules" label-width="100px" label-suffix="：" class="form-edit dialog-border">
          <el-row>
            <el-col :span="24">
              <el-form-item label="上级分类">
                <el-input v-model="formData.ParentName" size="large" readonly placeholder="请选择">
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
          </el-row>
          <el-row>
            <el-col :span="12">
              <el-form-item label="标识" prop="Code">
                <el-input v-model="formData.Code" type="text" size="large" clearable placeholder="请输入" />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="名称" prop="Name">
                <el-input v-model="formData.Name" type="text" size="large" clearable placeholder="请输入" />
              </el-form-item>
            </el-col>
            <el-col :span="12">
              <el-form-item label="排序数字" prop="OrderNo">
                <el-input v-model="formData.OrderNo" type="text" size="large" clearable placeholder="请输入" />
              </el-form-item>
            </el-col>
            <el-col :span="12">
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

    <ChooseSingle v-if="chooseOption.visible" v-model="chooseOption.visible" :default-check-id="chooseOption.defaultCheckId" @pick="onPick" />>
  </div>
</template>
