<script setup lang="ts">
import dayjs from 'dayjs'
import api from '@/api'
import { DatePickShortcuts } from '@/utils/const'
import DialogDetail from '../../purchase/components/DialogDetail/index.vue'
import DialogExport from './components/DialogExport/index.vue'

defineOptions({
  name: 'PurchaseListIndex',
})

const loading = ref(false)
const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

const searchRangeDate = ref([])

const dataList = ref([])

const selectionDataList = ref([])

const pageQuery = ref<any>({
  Code: '',
  SupplierName: '',
  Status: 2,
})

function getDataList() {
  loading.value = true
  api.post('api/PurchaseRequest/get/pagelist', {
    PageInfo: pageInfo.value,
    ...pageQuery.value,
  }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
    }
  }).catch(() => {
    loading.value = false
  })
}

function searchDateChange(val: Array<string>) {
  if (!val) {
    pageQuery.value.ApplyTime = ''
    currentChange()
  }
  else {
    if (val.length === 2) {
      pageQuery.value.ApplyTime = `${val[0]};${val[1]}`
      currentChange()
    }
  }
}

function onSearch() {
  currentChange()
}

function onReset() {
  pageQuery.value = { Code: '', SupplierName: '', Status: 2 }
  searchRangeDate.value = []
  currentChange()
}

// --------详情Dialog----------

const dialogDetailOption = ref({
  visible: false,
  dataId: 0,
})

function onItemDetail(id: number) {
  dialogDetailOption.value.dataId = id
  dialogDetailOption.value.visible = true
}

// --------详情Dialog 结束----------

// --------导出Dialog----------

const exportOptions = ref({
  visible: false,
  selectedIds: '',
})

function onExportAll() {
  exportOptions.value.selectedIds = ''
  exportOptions.value.visible = true
}

function onExportSelected() {
  if (selectionDataList.value.length < 1) {
    useFaToast().warning('请先选择需要导出的数据！')
    return
  }
  const ids = selectionDataList.value.map((item: any) => item.Id).join(',')
  exportOptions.value.selectedIds = ids
  exportOptions.value.visible = true
}

// --------导出Dialog 结束----------

const orderByColumnMap = new Map<string, string>()

onMounted(() => {
  getDataList()
})
</script>

<template>
  <div>
    <FaPageMain>
      <div class="table-tool">
        <ul class="filter-container">
          <li class="filter-item">
            <label>申请编号</label>
            <el-input v-model="pageQuery.Code" clearable placeholder="请输入申请编号" @change="currentChange()" />
          </li>
          <li class="filter-item">
            <label>供应商</label>
            <el-input v-model="pageQuery.SupplierName" clearable placeholder="请输入供应商名称" @change="currentChange()" />
          </li>
          <li class="filter-item">
            <label>申请时间</label>
            <el-date-picker v-model="searchRangeDate" type="daterange" range-separator="至" start-placeholder="开始日期" end-placeholder="结束日期" value-format="YYYY-MM-DD" :shortcuts="DatePickShortcuts" @change="searchDateChange" />
          </li>
        </ul>
        <div class="btn-container">
          <el-button type="success" @click="onExportSelected">
            <template #icon>
              <FaIcon name="i-ep:download" />
            </template>
            导出选中
          </el-button>
          <el-button type="warning" @click="onExportAll">
            <template #icon>
              <FaIcon name="i-ep:download-filled" />
            </template>
            导出全部
          </el-button>
        </div>
      </div>

      <el-table v-loading="loading" class="my-4" :data="dataList" stripe highlight-current-row border height="calc(100vh - 310px)" row-key="Id" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataList = $event">
        <el-table-column type="selection" width="45" align="center" fixed />
        <el-table-column label="申请编号" prop="Code" min-width="150" align="center" sortable="custom" show-overflow-tooltip fixed />
        <el-table-column label="标题" prop="Title" min-width="200" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="原料分类" prop="RawCategory" width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="型号规格" prop="Spec" width="150" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="采购数量" prop="Quantity" width="110" align="center" sortable="custom">
          <template #default="{ row }">
            {{ row.Quantity?.toFixed(2) }}
          </template>
        </el-table-column>
        <el-table-column label="采购预算" prop="Budget" width="120" align="center" sortable="custom">
          <template #default="{ row }">
            ¥{{ row.Budget?.toFixed(2) }}
          </template>
        </el-table-column>
        <el-table-column label="采购方式" prop="PurchaseMethodName" width="100" align="center" sortable="custom" />
        <el-table-column label="供应商" prop="SupplierName" min-width="150" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="申请人" prop="ApplicantName" width="100" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="申请时间" prop="ApplyTime" :formatter="(_row, _column, cellValue, _index) => { return cellValue ? dayjs(cellValue).format('YYYY-MM-DD') : '' }" width="120" align="center" sortable="custom" />
        <el-table-column label="审批人" prop="ApproverName" width="100" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="审批时间" prop="ApproveTime" :formatter="(_row, _column, cellValue, _index) => { return cellValue ? dayjs(cellValue).format('YYYY-MM-DD') : '' }" width="120" align="center" sortable="custom" />
        <el-table-column label="备注" prop="Remark" min-width="150" align="left" show-overflow-tooltip />
        <el-table-column label="状态" prop="StatusName" width="100" align="center" fixed="right">
          <template #default="{ row }">
            <el-tag :type="row.Status === 2 ? 'success' : row.Status === 1 ? 'warning' : 'danger'">
              {{ row.StatusName }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="120" align="center" fixed="right">
          <template #default="{ row }">
            <el-button type="primary" size="small" plain @click="onItemDetail(row.Id)">
              详情
            </el-button>
          </template>
        </el-table-column>
      </el-table>
      <el-pagination
        class="mt-4 justify-end"
        v-model:current-page="pageInfo.PageIndex"
        v-model:page-size="pageInfo.PageSize"
        :page-sizes="[10, 20, 30, 40, 50, 100]"
        :total="dataTotal"
        layout="total, sizes, prev, pager, next, jumper"
        background
        @current-change="currentChange"
        @size-change="sizeChange"
      />
    </FaPageMain>

    <DialogDetail v-if="dialogDetailOption.visible" v-model="dialogDetailOption.visible" :data-id="dialogDetailOption.dataId" />
    <DialogExport v-if="exportOptions.visible" v-model="exportOptions.visible" :selected-ids="exportOptions.selectedIds" />
  </div>
</template>