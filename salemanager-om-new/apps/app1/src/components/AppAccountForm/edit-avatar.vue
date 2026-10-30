<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import api from '@/api'

defineOptions({
  name: 'EditAvatarForm',
})

const appAccountStore = useAppAccountStore()

const formRef = useTemplateRef<FormInstance>('formEditUserAvatar')
const formData = ref<any>({
  AvatarUrl: appAccountStore.userInfo.Avatar || '',
  Avatar: '',
})

const rules = ref<FormRules>({
  Avatar: [{ required: false, message: '请删除后重新上传', trigger: 'blur' }],
})

function onSubmit() {
  formRef.value?.validate((valid) => {
    if (valid) {
      if (formData.value.AvatarUrl === appAccountStore.userInfo.Avatar) {
        useFaToast().warning('未上传新头像')
        return
      }
      const postData = { ...formData.value }
      // console.warn('提交数据：', JSON.stringify(postData))
      // return
      api.post('/api/Current/modify/avatar', postData).then((res: any) => {
        if (res.Succeeded) {
          useFaToast().success(res.Data)
          appAccountStore.editUserAvatar(formData.value.AvatarUrl)
        }
        else {
          useFaToast().error(res.Data)
        }
      })
    }
    else {
      useFaToast().warning('请上传新的头像')
    }
  })
}
</script>

<template>
  <div class="flex-col-stretch-center w-full">
    <FaBlurReveal :delay="0.2" :duration="0.4" class="mb-6 space-y-2">
      <h3 class="text-4xl font-bold">
        修改头像
      </h3>
      <p class="text-sm text-muted-foreground lg:text-base">
        请选择新的头像图片上传
      </p>
    </FaBlurReveal>
    <el-form ref="formEditUserAvatar" :model="formData" :rules="rules" label-width="0" class="form-edit">
      <el-row>
        <el-col :span="24">
          <el-form-item prop="Avatar">
            <ImageUpload v-model:url="formData.AvatarUrl" v-model:url-store="formData.Avatar" :hide-tips="false" :width="140" :height="140" tag="avatar" />
          </el-form-item>
        </el-col>
      </el-row>
    </el-form>

    <FaButton size="lg" class="mt-8 w-full" @click="onSubmit">
      保存
    </FaButton>
  </div>
</template>
