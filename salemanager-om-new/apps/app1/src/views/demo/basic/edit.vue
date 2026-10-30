<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'
import { getEnumOptions } from '@/utils/common'
import { RegEx_Money } from '@/utils/const'
// import dayjs from '@/utils/dayjs'
import eventBus from '@/utils/eventBus'
import ChooseBatch from './components/ChooseBatch/index.vue'
import ChooseSingle from './components/ChooseSingle/index.vue'
import EditItem from './components/EditItem/index.vue'

defineOptions({
  name: 'ContractEdit',
})
const route = useRoute()
const router = useRouter()

const dataId = ref<number>(0)
const loading = ref(true)
const formRef = useTemplateRef<FormInstance>('formMain')
const formItemRef = useTemplateRef('dyItemComRef')
const formData = ref<any>({
  RegionFullArr: [],
})

function validatePassword2(__rule: any, value: any, callback: any) {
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
  Name: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Value: [
    { required: true, message: '请输入', trigger: 'blur' },
    { pattern: RegEx_Money, message: '数字、保留两位小数点' },
  ],
  RegionFullArr: [
    { type: 'array', required: true, message: '请选择地区', trigger: 'change' },
    { required: true, message: '请选择', trigger: ['change', 'blur'] },
  ],
  RegionAddress: [
    { required: false, message: '请输入', trigger: 'change' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  FlagText: [
    { required: true, message: '请选择', trigger: 'blur' },
  ],
  SignDate: [
    { required: true, message: '请选择', trigger: 'blur' },
  ],
  Remark: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 200, message: '长度范围在1-200之间' },
  ],
  Password: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Password2: [{ required: false, validator: validatePassword2 }],
})
const myOptions = ref({
  flagOptions: [] as any,
  cTypeOptions: [] as any,
})

/**
 * 页面加载
 */
onMounted(() => {
  dataId.value = Number(route.params.id) ?? 0
  getDataInfo()
})

// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/Contract/get/info', { params: { id: dataId.value } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      if (res.Data.RegionProvince.length > 0) {
        res.Data.RegionFullArr = [res.Data.RegionProvince, res.Data.RegionCity, res.Data.RegionDistrict]
      }
      // res.Data.AttachList = []
      // res.Data.AttachList2 = []
      // res.Data.ItemList = []
      // res.Data.ItemList = [{
      //   Id: 0,
      //   ContractId: 123,
      //   Name: 'aAAA',
      //   Price: 12,
      //   Amount: 22,
      //   Value: 0,
      //   Remark: '噶',
      // }]
      // res.Data.Avatar = '/uploads/user/avatar/c5dc84ff369d428dae083ee8439ebecc.png'
      // res.Data.AvatarUrl = 'http://localhost:6110/uploads/user/avatar/c5dc84ff369d428dae083ee8439ebecc.png'
      formData.value = res.Data
      myOptions.value.flagOptions = getEnumOptions(res.Extras.Enums, 'Flag')
      myOptions.value.cTypeOptions = getEnumOptions(res.Extras.Enums, 'CType')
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
        if (postData.RegionFullArr?.length) {
          postData.RegionProvince = postData.RegionFullArr[0]
          postData.RegionCity = postData.RegionFullArr[1]
          postData.RegionDistrict = postData.RegionFullArr[2]
          postData.RegionFull = postData.RegionFullArr.join('')
        }
        api.post(`api/Contract/${urlAction}`, postData).then((res: any) => {
          if (res.Succeeded) {
            useFaToast().success(res.Data)
            goBack(true)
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

// 返回列表页
function goBack(refreshList?: boolean) {
  if (refreshList) {
    eventBus.emit(router.currentRoute.value.meta.eventBusName as string)
  }
  router.push({ name: router.currentRoute.value.meta.listPageName as string })
}

// --------单选Dialog----------
const chooseSingleOption = ref({
  visible: false,
  defaultCheckValue: 0,
})

function onChooseSingleOpen() {
  chooseSingleOption.value.defaultCheckValue = formData.value.CustomerId
  chooseSingleOption.value.visible = true
}

function onChooseSinglePick(row: any) {
  formData.value.CustomerName = row.CarSysUserName
  // 清除验证错误提示
  formRef.value?.clearValidate('CustomerName')
}

// --------单选Dialog 结束----------

// --------多选 Dialog----------
const chooseBatchOption = ref({
  visible: false,
  defaultCheckValue: [1, 2, 3, 4, 5],
})

function onChooseBatchPick(_data: Array<any>) {
  // data.forEach((item: any) => {
  //   console.log(item.Id, '选择的')
  // })
}

// --------多选 Dialog 结束----------

// --------动态表格form----------

function onCalc(val: any) {
  formData.value.Value = val
}

// --------动态表格form 结束----------
</script>

<template>
  <div>
    <FaPageMain :title="dataId ? '编辑' : '新增'">
      <el-form ref="formMain" :model="formData" :rules="rules" label-width="140px" label-suffix="：" class="form-edit">
        <el-row>
          <el-col :span="12">
            <el-form-item label="标题" prop="Name">
              <el-input v-model="formData.Name" type="text" size="large" clearable placeholder="请输入" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="合同类型" prop="CType">
              <el-select v-model="formData.CType" size="large" placeholder="请选择">
                <el-option v-for="item in myOptions.cTypeOptions" :key="item.Value" :label="item.Label" :value="Number(item.Value)" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="签订日期" prop="SignDate">
              <el-date-picker v-model="formData.SignDate" type="date" size="large" value-format="YYYY-MM-DD" :default-value="new Date()" placeholder="选择" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="金额" prop="Value">
              <el-input v-model="formData.Value" type="text" size="large" clearable placeholder="请输入" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="省市区" prop="RegionFullArr">
              <PcasCascader v-model="formData.RegionFullArr" format="name" size="large" class="w-full" />
              <!-- <FaCascader v-model="value" :options placeholder="请选择地区" clearable /> -->
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="详细地址" prop="RegionAddress">
              <el-input v-model="formData.RegionAddress" type="text" size="large" clearable placeholder="请输入" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="可选可填" prop="Company">
              <el-select v-model="formData.Company" filterable allow-create default-first-option size="large" placeholder="请选择或输入">
                <el-option label="AAAAAA" value="AAAAAA" />
                <el-option label="BBBBBB" value="BBBBBB" />
                <el-option label="CCCCCC" value="CCCCCC" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :span="24">
            <el-form-item label="备注" prop="Remark">
              <el-input v-model="formData.Remark" type="textarea" :autosize="{ minRows: 3, maxRows: 5 }" maxlength="200" clearable show-word-limit placeholder="请输入" />
            </el-form-item>
          </el-col>
        </el-row>
        <el-row>
          <el-col :span="24">
            <FaPageMain title="其他信息">
              <el-row>
                <el-col :span="12">
                  <el-form-item label="供应商名称" prop="CustomerName">
                    <el-input v-model="formData.CustomerName" size="large" :clearable="true" placeholder="请选择">
                      <template #append>
                        <el-button @click="onChooseSingleOpen()">
                          <template #icon>
                            <FaIcon name="i-ep:search" />
                          </template>
                        </el-button>
                      </template>
                    </el-input>
                  </el-form-item>
                </el-col>
                <el-col :span="12">
                  <el-form-item label="手机号" prop="CarSysUserPhone">
                    <el-input v-model="formData.CarSysUserPhone" maxlength="11" type="text" size="large" clearable placeholder="请输入" />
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
              </el-row>
            </FaPageMain>
          </el-col>
        </el-row>
        <el-row>
          <el-col :span="24">
            <FaPageMain title="文件上传">
              <el-row>
                <el-col :span="24">
                  <el-form-item label="图片列表">
                    <ImagesUpload v-model:files="formData.AttachList" />
                  </el-form-item>
                </el-col>
              </el-row>
              <el-row>
                <el-col :span="24">
                  <el-form-item label="单图">
                    <ImageUpload v-model:url="formData.AvatarUrl" v-model:url-store="formData.Avatar" tag="user/avatar" />
                  </el-form-item>
                </el-col>
              </el-row>
              <el-row>
                <el-col :span="24">
                  <el-form-item label="附件">
                    <FileUpload v-model:files="formData.AttachList2" tag="mp" />
                  </el-form-item>
                </el-col>
              </el-row>
            </FaPageMain>
          </el-col>
        </el-row>
        <el-row>
          <el-col :span="24">
            <FaPageMain title="编辑表格">
              <EditItem ref="dyItemComRef" v-model="formData.ItemList" v-model:data-Id="formData.Id" @calc="onCalc" />
            </FaPageMain>
          </el-col>
        </el-row>
      </el-form>
    </FaPageMain>

    <FaFixedBar position="bottom" class="flex gap-4 justify-center">
      <ElButton size="large" @click="goBack(false)">
        取消
      </ElButton>
      <ElButton type="primary" size="large" @click="onSubmit">
        提交
      </ElButton>
    </FaFixedBar>

    <ChooseSingle v-if="chooseSingleOption.visible" v-model="chooseSingleOption.visible" v-model:default-check-value="chooseSingleOption.defaultCheckValue" :search="{ Status: true, CType: 2 }" @pick="onChooseSinglePick" />
    <ChooseBatch v-if="chooseBatchOption.visible" v-model="chooseBatchOption.visible" v-model:default-check-value="chooseBatchOption.defaultCheckValue" :search="{ Status: true, CType: 2 }" @pick="onChooseBatchPick" />
  </div>
</template>
