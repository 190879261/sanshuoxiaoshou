<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'
import { getEnumOptions, toChineseNumber } from '@/utils/common'
import { RegEx_CellPhone, RegEx_Money, TaxRateOptions } from '@/utils/const'
// import dayjs from '@/utils/dayjs'
import eventBus from '@/utils/eventBus'
import { add as mathAdd, subtract as mathSubtract, numbertoFixed } from '@/utils/math'
import EditItem from './components/EditItem/index.vue'

defineOptions({
  name: 'OrderSalePreEdit',
})
const route = useRoute()
const router = useRouter()

const dataId = ref<number>(0)
const loading = ref(true)
const formRef = useTemplateRef<FormInstance>('formMain')
// const formItemRef = useTemplateRef('dyItemComRef')
const formData = ref<any>({
  ItemList: [
    {
      Id: 0,
      GroupName: '',
      ItemList: [],
    },
  ],
})

const rules = ref<FormRules>({
  Code: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Name: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  Spec: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  CustomerName: [
    { required: true, message: '请选择', trigger: 'blur' },
  ],
  CustomerContactName: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 50, message: '长度范围在1-50之间' },
  ],
  CustomerContactPhone: [
    { required: false, message: '请输入', trigger: 'blur' },
    { pattern: RegEx_CellPhone, message: '请输入正确的手机号码' },
  ],
  DeliveryAddress: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 200, message: '长度范围在1-50之间' },
  ],
  OrderDate: [
    { required: true, message: '请选择', trigger: 'blur' },
  ],
  TotalPrice: [
    { required: true, message: '请输入', trigger: 'blur' },
    { pattern: RegEx_Money, message: '请输入正确的金额' },
  ],
  Balance: [
    { required: false, message: '请输入', trigger: 'blur' },
    { pattern: RegEx_Money, message: '请输入正确的金额' },
  ],
  OrderPrice: [
    { required: true, message: '请输入', trigger: 'blur' },
    { pattern: RegEx_Money, message: '请输入正确的金额' },
  ],
  TaxRate: [
    { required: true, message: '请选择', trigger: 'blur' },
  ],
  TaxValue: [
    { required: true, message: '请输入', trigger: 'blur' },
    { pattern: RegEx_Money, message: '请输入正确的金额' },
  ],
  IncludedTaxValue: [
    { required: true, message: '请输入', trigger: 'blur' },
    { pattern: RegEx_Money, message: '请输入正确的金额' },
  ],
  Remark: [
    { required: false, message: '请输入', trigger: 'blur' },
    { min: 1, max: 200, message: '长度范围在1-200之间' },
  ],
})
const myOptions = ref({
  deliveryManOptions: [] as any,
  deliveryModeOptions: [] as any,
  signMainOptions: [] as any,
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
  api.get('api/OrderSale/get/info', { params: { id: dataId.value } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      res.Data.IsBalance = Number(res.Data.Balance) > 0
      if (!res.Data.IsBalance) {
        delete res.Data.Balance
      }
      formData.value = res.Data
      myOptions.value.deliveryManOptions = getEnumOptions(res.Extras.Enums, 'order_pre_delivery_man')
      myOptions.value.deliveryModeOptions = getEnumOptions(res.Extras.Enums, 'order_pre_delivery_mode')
      myOptions.value.signMainOptions = getEnumOptions(res.Extras.Enums, 'order_pre_sign_man')
    }
  })
}

// 父组件 script
const groupRefs = ref<any[]>([])

function setGroupRef(el: any, index: number) {
  groupRefs.value[index] = el
}

// function onAddGroup() {
// formData.value.ItemList.push({
//   Id: 0,
//   GroupName: '',
//   ItemList: [],
// })
// }

function onDelGroup(index: any) {
  formData.value.ItemList.splice(index, 1)
  onCalcTotalPrice(null, null)
}

function onCalcTotalPrice(_val: any, _gIndex: any) {
  // if (gIndex) {
  // // 更新明细的小计
  //   formData.value.ItemList[gIndex].TotalPrice = val
  // }

  let total = 0
  for (let i = 0; i < formData.value.ItemList.length; i++) {
    let itemTotal = 0
    ;(formData.value.ItemList[i].ItemList || []).forEach((item: any) => {
      itemTotal = numbertoFixed(mathAdd(itemTotal, item.Value ?? 0), 2)
      total = numbertoFixed(mathAdd(total, item.Value ?? 0), 2)
    })
    formData.value.ItemList[i].TotalPrice = itemTotal
  }
  formData.value.TotalPrice = total

  onCalcTax()
}

const onSubmit = useDebounceFn(async () => {
  // 主表单校验
  const mainValid = await new Promise<boolean>((resolve) => {
    formRef.value?.validate(valid => resolve(valid))
  })
  if (!mainValid) {
    useFaToast().warning('内容填写有误')
    return
  }

  // 子表格校验
  try {
    await Promise.all(groupRefs.value.filter(Boolean).map(ref => ref.dyItemFormValide()))
  }
  catch {
    return
  }

  // 提交
  const urlAction = formData.value.Id > 0 ? 'edit' : 'add'
  const postData = { ...formData.value }
  postData.Balance = postData.IsBalance ? postData.Balance : 0
  const res = await api.post(`api/OrderSalePre/${urlAction}`, postData) as any
  if (res.Succeeded) {
    useFaToast().success(res.Data)
    goBack(true)
  }
  else {
    useFaToast().error(res.Data)
  }
}, 300)

// 返回列表页
function goBack(refreshList?: boolean) {
  if (refreshList) {
    eventBus.emit(router.currentRoute.value.meta.eventBusName as string)
  }
  router.push({ name: router.currentRoute.value.meta.listPageName as string })
}

// -------- 输入 自动远程搜索 ----------

async function querySearchFetch(queryString: string, cb: any) {
  // if (!queryString) {
  //   cb([])
  //   return
  // }

  const pageQuery = {
    PageInfo: {
      PageIndex: 1,
      PageSize: 20,
      OrderBy: 'Id DESC',
    },
    Name: queryString,
  }
  api.post('api/CustomerInfo/get/pagelist', pageQuery).then((res: any) => {
    if (res.Succeeded) {
      const result = res.Data.Items.map((item: any) => ({
        value: item.Name,
        id: item.Id,
        Name: item.Name,
        ContactName: item.ContactName,
        ContactPhone: item.ContactPhone,
        Address: item.Address,
      }))
      cb(result)
    }
    else {
      cb([])
    }
  })
}
function handleSelectAuto(item: any) {
  formData.value.CustomerId = item.id
  formData.value.CustomerName = item.value
  formData.value.CustomerContactName = item.ContactName
  formData.value.CustomerContactPhone = item.ContactPhone
  formData.value.DeliveryAddress = item.Address
  // 清空验证
  formRef.value?.clearValidate(['CustomerName', 'CustomerContactName', 'CustomerContactPhone', 'DeliveryAddress'])
}

function clearSelectAuto() {
  delete formData.value.CustomerId
  delete formData.value.CustomerName
  delete formData.value.CustomerContactName
  delete formData.value.CustomerContactPhone
  delete formData.value.DeliveryAddress
}

// -------- 输入 自动远程搜索 end ----------

// --------单选 Dialog----------
const chooseSingleOption = ref({
  visible: false,
  defaultCheckValue: 0,
})

function onChooseSinglePick(rows: any[]) {
  rows.forEach(row => {
    formData.value.ItemList.push(row)
  })
  setTimeout(() => {
    onCalcTotalPrice(null, null)
    onCalcTax()
  }, 300)
}

// --------单选Dialog 结束----------

// 计算税额和含税总金额
function onCalcTax() {
  // 订单金额
  const totalPrice = formData.value.TotalPrice
  // 税率 0、1、3等
  const taxRate = formData.value.TaxRate
  // 税额
  const taxValue = Number((totalPrice * (taxRate / 100)).toFixed(2))
  // 含税金额
  const includedTaxValue = numbertoFixed(mathAdd(totalPrice, taxValue), 2)

  formData.value.TaxValue = taxValue
  formData.value.IncludedTaxValue = includedTaxValue

  onCalcOrderPrice()
}

// 计算订单最终金额
function onCalcOrderPrice() {
  const balance = formData.value.IsBalance ? Number(formData.value.Balance ?? 0) : 0
  const includedTaxValue = formData.value.IncludedTaxValue
  formData.value.OrderPrice = numbertoFixed(mathSubtract(includedTaxValue, balance), 2)
}
</script>

<template>
  <div>
    <FaPageMain :title="dataId ? '编辑' : '新增'">
      <el-form ref="formMain" :model="formData" :rules="rules" label-width="110px" label-suffix="：" class="form-edit">
        <el-row>
          <el-divider content-position="left">
            基本信息
          </el-divider>
          <el-col :span="12">
            <el-form-item label="订单编号" prop="Code">
              <el-input v-model="formData.Code" type="text" size="large" clearable placeholder="留空则由系统自动生成" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="名称" prop="Name">
              <el-input v-model="formData.Name" type="text" size="large" clearable placeholder="请输入" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="规格型号" prop="Spec">
              <el-input v-model="formData.Spec" type="text" size="large" clearable placeholder="请输入" />
            </el-form-item>
          </el-col>

          <el-divider content-position="left">
            客户信息
          </el-divider>
          <el-col :span="8">
            <el-form-item label="客户" prop="CustomerName">
              <el-autocomplete
                v-model="formData.CustomerName"
                :fetch-suggestions="querySearchFetch"
                :trigger-on-focus="true"
                clearable
                size="large"
                placeholder="请输入客户名称"
                @select="handleSelectAuto"
                @clear="clearSelectAuto"
              />
            </el-form-item>
          </el-col>
          <el-col :span="8">
            <el-form-item label="联系人" prop="CustomerContactName">
              <el-input v-model="formData.CustomerContactName" type="text" size="large" clearable placeholder="请输入" />
            </el-form-item>
          </el-col>
          <el-col :span="8">
            <el-form-item label="联系电话" prop="CustomerContactPhone">
              <el-input v-model="formData.CustomerContactPhone" maxlength="11" type="text" size="large" clearable placeholder="请输入" />
            </el-form-item>
          </el-col>
          <el-col :span="8">
            <el-form-item label="配送方式" prop="DeliveryMode">
              <el-select v-model="formData.DeliveryMode" filterable allow-create default-first-option size="large" placeholder="请选择或输入">
                <el-option v-for="item in myOptions.deliveryModeOptions" :key="item.Value" :label="item.Label" :value="item.Value" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :span="8">
            <el-form-item label="交货地址" prop="DeliveryAddress">
              <el-input v-model="formData.DeliveryAddress" type="text" size="large" clearable placeholder="请输入" />
            </el-form-item>
          </el-col>
          <el-col :span="8">
            <el-form-item label="日期" prop="OrderDate">
              <el-date-picker v-model="formData.OrderDate" type="date" size="large" value-format="YYYY-MM-DD" :default-value="new Date()" placeholder="选择" />
            </el-form-item>
          </el-col>

          <el-divider content-position="left">
            销售单产品明细
          </el-divider>
          <el-col :span="24">
            <div class="px-[40px] py-[10px]">
              <el-button type="success" @click="chooseSingleOption.visible = true">
                添加产品
              </el-button>
              <el-card v-for="(group, gIndex) in formData.ItemList" :key="gIndex" class="mt-[16px]" shadow="hover">
                <template #header>
                  <div class="flex items-center justify-between">
                    <div class="flex">
                      <span>{{ toChineseNumber(Number(gIndex) + 1) }}、</span>
                      <el-input v-model="group.Name" placeholder="产品名称" class="w-[300px]" />
                    </div>
                    <div>
                      <el-button type="danger" size="small" @click="onDelGroup(gIndex)">
                        删除
                      </el-button>
                    </div>
                  </div>
                </template>
                <EditItem
                  :ref="el => setGroupRef(el, Number(gIndex))"
                  v-model="group.ItemList"
                  :data-id="formData.Id"
                  @calc="(val) => onCalcTotalPrice(val, gIndex)"
                />
              <!-- <template #footer>
                  脚步
                </template> -->
              </el-card>
            </div>
          </el-col>

          <el-divider content-position="left">
            金额信息
          </el-divider>
          <el-col :span="6">
            <el-form-item label="合计" prop="TotalPrice">
              <el-input v-model="formData.TotalPrice" type="text" size="large" clearable placeholder="请输入" @change="onCalcTax" />
            </el-form-item>
          </el-col>
          <el-col :span="6">
            <el-form-item label="税率" prop="TaxRate">
              <el-select v-model="formData.TaxRate" size="large" placeholder="请选择" @change="onCalcTax">
                <el-option v-for="item in TaxRateOptions" :key="item.Value" :label="item.Label" :value="item.Value" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :span="6">
            <el-form-item label="税额" prop="TaxValue">
              <el-input v-model="formData.TaxValue" type="text" size="large" clearable placeholder="请输入" @change="onCalcTax" />
            </el-form-item>
          </el-col>
          <el-col :span="6">
            <el-form-item label="含税金额" prop="IncludedTaxValue">
              <el-input v-model="formData.IncludedTaxValue" type="text" size="large" clearable placeholder="请输入" @change="onCalcTax" />
            </el-form-item>
          </el-col>
          <el-col :span="6">
            <el-form-item label="" prop="Balance">
              <div class="flex gap-6">
                <el-checkbox v-model="formData.IsBalance" label="优惠" size="large" @change="onCalcTax" />
                <el-input v-show="formData.IsBalance" v-model="formData.Balance" type="text" size="large" clearable placeholder="请输入" @change="onCalcOrderPrice" />
              </div>
            </el-form-item>
          </el-col>
          <el-col :span="6">
            <el-form-item label="订单金额" prop="OrderPrice">
              <el-input v-model="formData.OrderPrice" type="text" size="large" clearable placeholder="请输入" />
            </el-form-item>
          </el-col>

          <el-divider content-position="left">
            其他信息
          </el-divider>
          <el-col :span="12">
            <el-form-item label="发货人" prop="DeliveryMan">
              <el-select v-model="formData.DeliveryMan" filterable allow-create default-first-option size="large" placeholder="请选择或输入">
                <el-option v-for="item in myOptions.deliveryManOptions" :key="item.Value" :label="item.Label" :value="item.Value" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="签收人" prop="SignMan">
              <el-select v-model="formData.SignMan" filterable allow-create default-first-option size="large" placeholder="请选择或输入">
                <el-option v-for="item in myOptions.signMainOptions" :key="item.Value" :label="item.Label" :value="item.Value" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :span="24">
            <el-form-item label="备注" prop="Remark">
              <el-input v-model="formData.Remark" type="textarea" :autosize="{ minRows: 3, maxRows: 5 }" maxlength="200" clearable show-word-limit placeholder="请输入" />
            </el-form-item>
          </el-col>
        </el-row>
      </el-form>

      <ChooseProductInfoSingle v-if="chooseSingleOption.visible" v-model="chooseSingleOption.visible" v-model:default-check-value="chooseSingleOption.defaultCheckValue" :search="{ Status: true }" @pick="onChooseSinglePick" />
    </FaPageMain>

    <FaFixedBar position="bottom" class="flex gap-4 justify-center">
      <ElButton size="large" @click="goBack(false)">
        取消
      </ElButton>
      <ElButton type="primary" size="large" @click="onSubmit">
        提交
      </ElButton>
    </FaFixedBar>
  </div>
</template>
