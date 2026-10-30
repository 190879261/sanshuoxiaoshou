<script setup lang="ts">
import api from '@/api'
import router from '@/router'
// import { getEnumOptions } from '@/utils/common'
import { DatePickShortcuts } from '@/utils/const'
import dayjs from '@/utils/dayjs'
import eventBus from '@/utils/eventBus'
import DialogExport from '../order-pre/components/DialogExport/index.vue'
import DialogExport2 from './components/DialogExport/index.vue'

defineOptions({
  name: 'OrderSaleIndex',
})
const { auth } = useAppAuth()
const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

// 列表
const loading = ref(false)
const dataList = ref([])

const pageQuery = ref<any>({
  OrderType: 2,
  Name: '',
})
// const myOptions = ref({
//   flagOptions: [] as any,
// })

// 搜索时间
const searchRangeDate = ref([])

// 批量选择的
const selectionDataList = ref([])

/**
 * 页面加载
 */
onMounted(() => {
  getDataList()
  eventBus.on(router.currentRoute.value.meta.eventBusName as string, () => {
    getDataList()
  })
})

onBeforeUnmount(() => {
  eventBus.off(router.currentRoute.value.meta.eventBusName as string)
})

/**
 * 获取数据列表
 */
function getDataList() {
  loading.value = true
  api.post('api/OrderSale/get/pagelist', {
    PageInfo: pageInfo.value,
    ...pageQuery.value,
  }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount

      // myOptions.value.flagOptions = getEnumOptions(res.Extras.Enums, 'Flag')
    }
  })
}

// 切换状态
function onSwitchStatus(row: any) {
  const sourceData = !row.Status
  api.get('api/OrderSale/switch/status', { params: { id: row.Id } }).then((res: any) => {
    if (res.Succeeded) {
      useFaToast().success(res.Data)
    }
    else {
      useFaToast().error(res.Data)
    }
  }).catch(() => {
    row.Status = sourceData
  })
}

// 删除
function onDelete() {
  const ids: number[] = []
  selectionDataList.value.forEach((item: any) => {
    ids.push(item.Id)
  })
  if (ids.length < 1) {
    useFaToast().warning('请先选择需要删除的数据！')
    return
  }
  useFaModal().confirm({
    title: '确认操作',
    content: '确定要删除吗？',
    onConfirm: () => {
      api.delete('api/OrderSale/Delete', { params: { ids: ids.join(',') } }).then((res: any) => {
        if (res.Succeeded) {
          useFaToast().success(res.Data)
          currentChange()
        }
        else {
          useFaToast().error(res.Data)
        }
      })
    },
    onCancel: () => {},
  })
}

// 日期范围搜索
function searchDateChange(val: Array<string>) {
  if (!val) {
    pageQuery.value.OrderDate = ''
    currentChange()
  }
  else {
    if (val.length === 2) {
      pageQuery.value.OrderDate = `${val[0]};${val[1]}`
      currentChange()
    }
  }
}

// 每行数据是否可选
function dataItemSelectable(row: any) {
  // 禁用:false，启用：true
  return !row.IsSuper
}

// 排序字段映射
const orderByColumnMap = new Map<string, string>()
orderByColumnMap.set('CTypeName', 'CType')

// -------------- 导出弹框 --------------
const exportOptions = ref({
  visible: false,
  dataId: 0,
  obj: {},
})

function onExportDialogOpen(row: any) {
  exportOptions.value.dataId = row.Id
  exportOptions.value.obj = row
  exportOptions.value.visible = true
}

// -------------- 导出弹框 end --------------

// -------------- 导出弹框2 --------------
const exportOptions2 = ref({
  visible: false,
  dataId: 0,
  obj: {},
})

function onExportDialogOpen2(row: any) {
  exportOptions2.value.dataId = row.Id
  exportOptions2.value.obj = row
  exportOptions2.value.visible = true
}

// -------------- 导出弹框2 end --------------
</script>

<template>
  <div>
    <FaPageMain>
      <div class="table-tool">
        <ul class="filter-container">
          <li class="filter-item">
            <label>订单编号</label>
            <el-input v-model="pageQuery.Code" clearable placeholder="请输入" @change="currentChange()" />
          </li>
          <li class="filter-item">
            <label>订单名称</label>
            <el-input v-model="pageQuery.Name" clearable placeholder="请输入" @change="currentChange()" />
          </li>
          <li class="filter-item">
            <label>客户名称</label>
            <el-input v-model="pageQuery.CustomerName" clearable placeholder="请输入" @change="currentChange()" />
          </li>
          <li class="filter-item">
            <label>日期</label>
            <el-date-picker v-model="searchRangeDate" type="daterange" range-separator="至" start-placeholder="开始日期" end-placeholder="结束日期" value-format="YYYY-MM-DD" :shortcuts="DatePickShortcuts" @change="searchDateChange" />
          </li>
        </ul>
        <div class="btn-container">
          <!-- <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.add`" type="primary" @click="router.push({ name: router.currentRoute.value.meta.editPageName as string as string, params: { id: 0 } })">
            <template #icon>
              <FaIcon name="i-ep:plus" />
            </template>
            添加
          </el-button> -->
          <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.delete`" type="danger" @click="onDelete">
            <template #icon>
              <FaIcon name="i-ep:delete" />
            </template>
            删除
          </el-button>
        </div>
      </div>

      <el-table v-loading="loading" class="my-4" :data="dataList" stripe highlight-current-row border height="calc(100vh - 310px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataList = $event">
        <el-table-column type="selection" align="center" :selectable="dataItemSelectable" fixed />
        <el-table-column label="订单编号" prop="Code" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="订单名称" prop="Name" min-width="180" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="规格型号" prop="Spec" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="客户名称" prop="CustomerName" min-width="200" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="联系信息" prop="CustomerContactName" width="180" align="center" sortable="custom" show-overflow-tooltip>
          <template #default="{ row }">
            {{ row.CustomerContactName }} / {{ row.CustomerContactPhone }}
          </template>
        </el-table-column>
        <el-table-column label="日期" prop="OrderDate" :formatter="(_row, _column, cellValue, _index) => { return cellValue ? dayjs(cellValue).format('YYYY-MM-DD') : '' }" width="140" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="合计金额" prop="TotalPrice" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="税率" prop="TaxRate" width="90" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="税额" prop="TaxValue" min-width="100" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="含税总价" prop="IncludedTaxValue" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="优惠" prop="Balance" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="订单金额" prop="OrderPrice" min-width="120" align="center" sortable="custom" show-overflow-tooltip />

        <el-table-column label="送货方式" prop="DeliveryMode" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="送货地址" prop="DeliveryAddress" min-width="240" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="发货人" prop="DeliveryMode" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="签收人" prop="SignMan" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="状态" prop="Status" sortable="custom" width="100" align="center">
          <template #default="{ row }">
            <el-switch v-model="row.Status" :disabled="!(auth([`${router.currentRoute.value.meta.authPrefix}.edit`]))" @change="onSwitchStatus(row)" />
          </template>
        </el-table-column>
        <el-table-column label="备注" prop="Remark" min-width="200" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="创建人" prop="CreatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="创建时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="修改人" prop="UpdatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="修改时间" prop="UpdatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="操作" width="300" align="center" fixed="right">
          <template #default="{ row }">
            <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.export`" type="info" size="small" plain @click="onExportDialogOpen(row)">
              导出销售单
            </el-button>
            <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.export`" type="success" size="small" plain @click="onExportDialogOpen2(row)">
              导出发货单
            </el-button>
            <!-- <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.edit`" size="small" plain @click="router.push({ name: router.currentRoute.value.meta.editPageName as string as string, params: { id: row.Id } })">
              编辑
            </el-button> -->
            <el-button type="primary" size="small" plain @click="router.push({ name: router.currentRoute.value.meta.showPageName as string as string, params: { id: row.Id } })">
              详情
            </el-button>
          </template>
        </el-table-column>
      </el-table>
      <FaPagination :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
    </FaPageMain>

    <DialogExport v-if="exportOptions.visible" v-model="exportOptions.visible" v-model:id="exportOptions.dataId" v-model:obj="exportOptions.obj" />
    <DialogExport2 v-if="exportOptions2.visible" v-model="exportOptions2.visible" v-model:id="exportOptions2.dataId" v-model:obj="exportOptions2.obj" />
  </div>
</template>
