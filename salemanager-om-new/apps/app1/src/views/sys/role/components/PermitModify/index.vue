<script setup lang="ts">
import { useDebounceFn } from '@vueuse/core'
import api from '@/api'

const props = withDefaults(
  defineProps<{
    width?: string
    dataId: number
  }>(),
  {
    width: '70%',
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
const permitData = ref<any>([])
const permitDataTable = ref<any>([])
const permitResult = ref<any>([]) // 默认选中数据
const rowSpan = ref<any>([])

onMounted(() => {
  getDataInfo()
})

// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/sysRole/get/permit/list', { params: { roleId: props.dataId } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      permitData.value = res.Data
      const arr: any[] = []
      const rowspan: any[] = []
      permitData.value.forEach((item: any) => {
        for (let i = 0; i < item.HandlerList.length; i++) {
          const rdata = {
            ...item,
            ...item.HandlerList[i],
          }
          rdata.combineNum = item.HandlerList.length // 长度
          delete rdata.HandlerList
          rdata.PermitList.forEach((v: any) => {
            if (v.IsChecked) {
              permitResult.value.push(v.PermitId)
            }
          })
          permitResult.value.push()
          arr.push(rdata)
          if (i === 0) {
            rowspan.push(item.HandlerList.length)
          }
          else {
            rowspan.push(0)
          }
        }
      })
      permitDataTable.value = arr
      rowSpan.value = rowspan
    }
  })
}

// 权限checkbox点击事件
function permitCheckBoxChange(val: any) {
  if (val.IsChecked) {
    if (!permitResult.value.includes(val.PermitId)) {
      permitResult.value.push(val.PermitId)
    }
  }
  else {
    const index = permitResult.value.indexOf(val.PermitId)
    if (index !== -1) {
      permitResult.value.splice(index, 1)
    }
  }
}

// 合并行
function objectSpanMethod({ rowIndex, columnIndex }: { rowIndex: number, columnIndex: number }) {
  if ([0].includes(columnIndex)) {
    const _row = rowSpan.value[rowIndex]
    const _col = _row > 0 ? 1 : 0 // 如果这一行隐藏了，这列也隐藏
    return {
      rowspan: _row,
      colspan: _col,
    }
  }
}

// 提交
const onSubmit = useDebounceFn(() => {
  const postData = { RoleId: props.dataId, Permits: permitResult.value.join(',') }
  api.post(`api/sysrole/update/permit`, postData).then((res: any) => {
    if (res.Succeeded) {
      useFaToast().success('设置成功')
      emits('ok')
      onCancel()
    }
    else {
      useFaToast().error(res.Data)
    }
  })
}, 300)

function onCancel() {
  visible.value = false
}
// 判断当前行是否全部选中
function isRowAllChecked(row: any) {
  return row.PermitList.every((item: any) => item.IsChecked)
}

// 判断当前行是否部分选中
function isRowPartiallyChecked(row: any) {
  const checked = row.PermitList.filter((item: any) => item.IsChecked).length
  return checked > 0 && checked < row.PermitList.length
}

// 切换当前行的选中状态
function toggleRowCheck(row: any, checked: any) {
  // 如果当前是半选中，则第一次点击应当取消全选
  const shouldCheck = checked && !isRowPartiallyChecked(row)
  const newStatus = !!shouldCheck

  row.PermitList.forEach((item: any) => {
    item.IsChecked = newStatus
    permitCheckBoxChange(item)
  })
}
</script>

<template>
  <div>
    <el-dialog v-model="visible" title="配置权限" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <div class="dialog-border">
          <el-table v-if="permitData.length > 0" v-loading="loading" height="560px" :data="permitDataTable" border style="width: 100%;" :span-method="objectSpanMethod">
            <el-table-column property="ModuleName" class="powerLeft" width="130" align="center" label="所属模块" />
            <el-table-column property="HandlerName" min-width="120" align="center" label="功能菜单">
              <template #default="{ row }">
                <div class="my-handler">
                  <span>{{ row.HandlerName }}</span>
                  <!-- 全选/取消全选 -->
                  <el-checkbox :indeterminate="isRowPartiallyChecked(row)" :model-value="isRowAllChecked(row)" style="margin-left: 30px; font-weight: bold;" @change="toggleRowCheck(row, $event)">
                    全选
                  </el-checkbox>
                </div>
              </template>
            </el-table-column>
            <el-table-column property="PermitList" min-width="350" align="left" label="操作">
              <template #default="{ row }">
                <el-checkbox v-for="(item, index) in row.PermitList" :key="index" v-model="item.IsChecked" :label="item.PermitId" @change="permitCheckBoxChange(item)">
                  {{ item.PermitName }}
                </el-checkbox>
              </template>
            </el-table-column>
          </el-table>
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

<style lang="css" scoped>
.my-handler {
  display: flex;
  align-items: center;
  justify-content: space-between;

  span {
    width: 100%;
    text-align: center;
  }

  label {
    width: 60px;
  }
}
</style>
