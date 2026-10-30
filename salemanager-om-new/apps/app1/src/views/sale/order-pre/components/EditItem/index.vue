<script setup lang="ts">
import type { FormInstance, FormRules } from 'element-plus'
import { ref } from 'vue'
import { RegEx_Money, RegEx_Money4 } from '@/utils/const'
import { add as mathAdd, numbertoFixed } from '@/utils/math'

const props = withDefaults(
  defineProps<{
    modelValue?: any // 回显的数据
    dataId?: number // 主数据Id
  }>(),
  {
    modelValue: () => [],
    dataId: 0,
  },
)

const emits = defineEmits<{
  (e: 'update:modelValue', value: any): void
  (e: 'calc', value: any): void
}>()

const formRef = useTemplateRef<FormInstance>('dyForm')

const dyTableClickRowIndex = ref<number>(-1)

const dyFormData = computed({
  get() {
    return {
      dyItemList: props.modelValue,
    }
  },
  set(val) {
    emits('update:modelValue', val)
  },
})

const rules = ref<FormRules>({
  Name: [{ required: true, message: '请选择', trigger: 'blur' }],
  Amount: [
    { required: true, message: '请输入' },
    { pattern: RegEx_Money, message: '最多2位小数' },
  ],
  Price: [
    { required: true, message: '请输入' },
    { pattern: RegEx_Money4, message: '最多2位小数' },
  ],
  Remark: [
    { required: true, message: '请输入', trigger: 'blur' },
    { min: 1, max: 500, message: '长度范围在1-500之间' },
  ],
})

function calcItem(row: any) {
  const amount = Number(row.Amount) // 数量
  const includedTaxPrice = Number(row.Price) // 含税单价
  const includedTaxValue = includedTaxPrice * amount // 含税金额 = 含税单价*数量
  row.Value = numbertoFixed(includedTaxValue, 2) // 含税金额

  calc()
}

function calc() {
  // 含税金额
  let includedTaxValue = 0 // 含税金额
  dyFormData.value.dyItemList.forEach((row: any) => {
    includedTaxValue = numbertoFixed(mathAdd(includedTaxValue, row.Value), 2)
  })
  emits('calc', includedTaxValue)
}

function onAddRow() {
  dyFormData.value.dyItemList.push({
    Id: 0,
    ContractId: props.dataId,
    Name: '',
    Price: 0,
    Amount: 1,
    Value: 0,
    Remark: '',
  })
}

// 清除验证错误提示
// formRef.value?.clearValidate(`dyItemList.${dyTableClickRowIndex.value}.ProductName`)

function onCopyRow() {
  if (dyFormData.value.dyItemList.length === 0) {
    useFaToast().warning('列表数据为空，无法复制')
    return
  }
  if (dyTableClickRowIndex.value > -1) {
    const tmpData = JSON.parse(JSON.stringify(dyFormData.value.dyItemList[dyTableClickRowIndex.value]))
    dyFormData.value.dyItemList.push(tmpData)
  }
}

function onDelRow() {
  dyFormData.value.dyItemList.splice(dyTableClickRowIndex.value, 1)
  dyTableClickRowIndex.value = dyFormData.value.dyItemList.length - 1
  calc()
}

function onDelRow2(index: number) {
  console.warn(index)
  dyFormData.value.dyItemList.splice(index, 1)
  dyTableClickRowIndex.value = dyFormData.value.dyItemList.length - 1
  calc()
}

function onClearRow() {
  if ((dyFormData.value.dyItemList || []).length === 0) {
    return
  }
  useFaModal().confirm({
    title: '确认信息',
    content: '确认清空吗？',
    onConfirm: () => {
      dyFormData.value.dyItemList.splice(0, dyFormData.value.dyItemList.length)
      dyTableClickRowIndex.value = -1
      calc()
    },
    onCancel: () => {},
  })
}

function tableItemRowClassName({ row, rowIndex }: { row: any, rowIndex: number }) {
  row.index = rowIndex
  return ''
}
function clickTableItemRow(row: any) {
  dyTableClickRowIndex.value = row.index
}

// 统计
function getSummaries(param: any) {
  const { columns, data } = param
  const sums: any[] = []

  columns.forEach((_column: any, index: number) => {
    if (index === 0) {
      sums[index] = '合计'
      return
    }

    if (index === 8) {
      let total = 0
      if (Object.keys(data).length > 0) {
        for (const item of data) {
          if (item.Value === null) {
            item.Value = 0
          }
          total = numbertoFixed(mathAdd(total, item.Value), 2)
        }
      }
      sums[index] = total
    }
  })
  return sums
}

// --------单选Dialog----------
const chooseSingleOption = ref({
  visible: false,
  defaultCheckValue: 0,
})

function onChooseSingleOpen(row: any) {
  chooseSingleOption.value.defaultCheckValue = row.Id
  chooseSingleOption.value.visible = true
}

function onChooseSinglePick(row: any) {
  // console.log(row)
  const currRowData = dyFormData.value.dyItemList[dyTableClickRowIndex.value]
  currRowData.Price = row.RetailPrice
  dyFormData.value.dyItemList[dyTableClickRowIndex.value] = { ...currRowData, ...row }
  calcItem(dyFormData.value.dyItemList[dyTableClickRowIndex.value])
  // formData.value.CustomerName = row.CarSysUserName
  // 清除验证错误提示
  formRef.value?.clearValidate(`dyItemList.${dyTableClickRowIndex.value}.Name`)
}

// --------单选Dialog 结束----------

defineExpose({
  dyItemFormValide() {
    return new Promise<void>((resolve, reject) => { // 加上 reject
      formRef.value?.validate((valid) => {
        if (valid) {
          resolve()
        }
        else {
          useFaToast().warning('内容验证不通过')
          reject(new Error('内容验证不通过'))
        }
      })
    })
  },
})
</script>

<template>
  <div>
    <div class="mb-[30px]">
      <el-row class="mb-[12px]">
        <el-button size="small" @click="onAddRow">
          添加
        </el-button>
        <el-button size="small" @click="onCopyRow">
          复制
        </el-button>
        <el-button size="small" @click="onDelRow">
          删除
        </el-button>
        <el-button size="small" @click="onClearRow">
          清空
        </el-button>
      </el-row>

      <el-form ref="dyForm" :model="dyFormData">
        <el-table :data="dyFormData.dyItemList" show-summary :summary-method="getSummaries" stripe highlight-current-row border height="100%" :row-class-name="tableItemRowClassName" @row-click="clickTableItemRow">
          <el-table-column label="序号" type="index" width="60" align="center" />
          <el-table-column label="名称" prop="Name" min-width="140" align="center">
            <template #default="{ row, $index }">
              <el-form-item :prop="`dyItemList.${$index}.Name`" :rules="rules.Name" label-width="0">
                <!-- <el-input v-model="row.Name" type="text" clearable placeholder="请输入" /> -->
                <el-input v-model="row.Name" size="large" readonly placeholder="请选择">
                  <template #append>
                    <el-button @click="onChooseSingleOpen(row)">
                      <template #icon>
                        <FaIcon name="i-ep:search" />
                      </template>
                    </el-button>
                  </template>
                </el-input>
              </el-form-item>
            </template>
          </el-table-column>
          <el-table-column label="品牌" prop="Brand" width="140" align="center">
            <template #default="{ row, $index }">
              <el-form-item :prop="`dyItemList.${$index}.Brand`" :rules="rules.Spec" label-width="0">
                <el-input v-model="row.Brand" type="Brand" clearable placeholder="请输入" />
              </el-form-item>
            </template>
          </el-table-column>
          <el-table-column label="规格型号" prop="Spec" width="160" align="center">
            <template #default="{ row, $index }">
              <el-form-item :prop="`dyItemList.${$index}.Spec`" :rules="rules.Spec" label-width="0">
                <el-input v-model="row.Spec" type="text" clearable placeholder="请输入" />
              </el-form-item>
            </template>
          </el-table-column>
          <el-table-column label="技术参数" prop="TechParam" min-width="160" align="center">
            <template #default="{ row, $index }">
              <el-form-item :prop="`dyItemList.${$index}.TechParam`" :rules="rules.TechParam" label-width="0">
                <el-input v-model="row.TechParam" type="text" clearable placeholder="请输入" />
              </el-form-item>
            </template>
          </el-table-column>
          <el-table-column label="单位" prop="Unit" width="120" align="center">
            <template #default="{ row, $index }">
              <el-form-item :prop="`dyItemList.${$index}.Unit`" :rules="rules.Unit" label-width="0">
                <el-input v-model="row.Unit" type="text" clearable placeholder="请输入" />
              </el-form-item>
            </template>
          </el-table-column>
          <el-table-column label="数量" prop="Amount" width="100" align="center">
            <template #default="{ row, $index }">
              <el-form-item :prop="`dyItemList.${$index}.Amount`" :rules="rules.Amount" label-width="0">
                <el-input v-model="row.Amount" type="text" placeholder="请输入" @change="calcItem(row)" />
              </el-form-item>
            </template>
          </el-table-column>
          <el-table-column label="单价" prop="Price" width="100" align="center">
            <template #default="{ row, $index }">
              <el-form-item :prop="`dyItemList.${$index}.Price`" :rules="rules.Price" label-width="0">
                <el-input v-model="row.Price" type="text" placeholder="请输入" @change="calcItem(row)" />
              </el-form-item>
            </template>
          </el-table-column>
          <el-table-column label="金额" prop="Value" width="120" align="center">
            <template #default="{ row, $index }">
              <el-form-item :prop="`dyItemList.${$index}.Value`" :rules="rules.Value" label-width="0">
                <el-input v-model="row.Value" type="text" readonly placeholder="" />
              </el-form-item>
            </template>
          </el-table-column>
          <!-- <el-table-column label="要求" prop="Remark" min-width="180" align="center">
            <template #default="{ row, $index }">
              <el-form-item :prop="`dyItemList.${$index}.Remark`" :rules="rules.Remark" label-width="0">
                <el-input v-model="row.Remark" type="text" clearable placeholder="请输入" />
              </el-form-item>
            </template>
          </el-table-column> -->
          <el-table-column label="操作" width="100" align="center" fixed="right">
            <template #default="{ $index }">
              <el-button type="danger" size="small" plain @click="onDelRow2($index)">
                删除
              </el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-form>

      <ChooseMaterialInfoSingle v-if="chooseSingleOption.visible" v-model="chooseSingleOption.visible" v-model:default-check-value="chooseSingleOption.defaultCheckValue" :search="{ Status: true }" @pick="onChooseSinglePick" />
    </div>
  </div>
</template>
