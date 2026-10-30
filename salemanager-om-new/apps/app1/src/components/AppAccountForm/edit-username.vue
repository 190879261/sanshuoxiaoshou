<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import api from '@/api'

defineOptions({
  name: 'EditUserNameForm',
})

const appAccountStore = useAppAccountStore()

const formRef = useTemplateRef<FormInstance>('formEditUserName')
const formData = ref<any>({
  UserName: '', // appAccountStore.userInfo.UserName,
})

const rules = ref<FormRules>({
  UserName: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 100, message: '长度范围在1-100之间' },
  ],
})

function onSubmit() {
  formRef.value?.validate((valid) => {
    if (valid) {
      if (formData.value.UserName === appAccountStore.userInfo.UserName) {
        useFaToast().warning('用户名未修改')
        return
      }

      api.get('/api/Current/modify/userName', { params: { userName: formData.value.UserName } }).then((res: any) => {
        if (res.Succeeded) {
          useFaToast().success(res.Data)
          appAccountStore.editUserName(formData.value.UserName)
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
}
</script>

<template>
  <div class="flex-col-stretch-center w-full">
    <FaBlurReveal :delay="0.2" :duration="0.4" class="mb-6 space-y-2">
      <h3 class="text-4xl font-bold">
        修改用户名
      </h3>
      <p class="text-sm text-muted-foreground lg:text-base">
        请输入新的用户名
      </p>
    </FaBlurReveal>
    <el-form ref="formEditUserName" :model="formData" :rules="rules" label-width="0" class="form-edit">
      <el-row>
        <el-col :span="24">
          <el-form-item label="" prop="UserName">
            <el-input v-model="formData.UserName" type="text" size="large" clearable placeholder="请输入新的用户名" />
          </el-form-item>
        </el-col>
      </el-row>
    </el-form>

    <FaButton size="lg" class="mt-8 w-full" @click="onSubmit">
      保存
    </FaButton>
  </div>
</template>
