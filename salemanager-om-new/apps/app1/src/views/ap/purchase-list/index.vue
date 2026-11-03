<script setup lang="ts">
import dayjs from 'dayjs'
import api from '@/api'
import { TreeEleProps, DatePickShortcuts } from '@/utils/const'
import DialogDetail from '../../purchase/components/DialogDetail/index.vue'
import DialogExport from './components/DialogExport/index.vue'

defineOptions({
  name: 'PurchaseListIndex',
})

// ------------------------------------------------ 左侧树形目录 ------------------------------------------------

const treeRef = ref()
const searchTreeTitle = ref<string>('')
const treeListData = ref<any>()

function getTreeList() {
  api.get('api/MaterialCategory/get/tree', { params: { search: searchTreeTitle.value } }).then((res: any) => {
    if (res.Succeeded) {
      res.Data ??= []
      treeListData.value = res.Data
    }
  })
}

function onTreeNodeClick(data: any) {
  if (pageQuery.value.CategoryId === data.Id) {
    pageQuery.value.CategoryId = 0
    treeRef.value.setCurrentKey(null)
  }
  else {
    pageQuery.value.CategoryId = data.Id
  }
  currentChange()
}

function onTreeRefresh() {
  pageQuery.value.CategoryId = 0
  treeRef.value.setCurrentKey(null)
  getTreeList()
  currentChange()
}

// ------------------------------------------------ 列表 ------------------------------------------------

const loading = ref(false)
const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

const searchRangeDate = ref([])
const dataList = ref([])
const selectionDataList = ref([])

const pageQuery = ref<any>({
  Code: '',
  SupplierName: '',
  Status: 2,
  CategoryId: 0,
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

// --------详情Dialog----------

const dialogDetailOption = ref({
  visible: false,
  dataId: 0,
})

function onItemDetail(id: number) {
  dialogDetailOption.value.dataId = id
  dialogDetailOption.value.visible = true
}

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

const orderByColumnMap = new Map<string, string>()

onMounted(() => {
  getTreeList()
  getDataList()
})
</script>

<template>
  <div class="flex flex-col h-full w-full absolute">
    <div>
      <FaLayoutContainer>
        <template #leftSide>
          <ElButtonGroup class="inline-flex w-full">
            <ElButton type="primary" class="w-full" disabled>
              原料分类
            </ElButton>
            <ElButton @click="onTreeRefresh">
              <template #icon>
                <FaIcon name="i-ep:refresh" />
              </template>
            </ElButton>
          </ElButtonGroup>
          <ElInput v-model="searchTreeTitle" placeholder="请输入关键词筛选" clearable class="mx-[0] my-[15px]" @change="getTreeList()" />
          <ElScrollbar>
            <div class="myTree-new">
              <el-tree ref="treeRef" :data="treeListData" :props="TreeEleProps" node-key="Id" empty-text="暂无数据" :expand-on-click-node="false" accordion @node-click="onTreeNodeClick">
                <template #default="{ node, data }">
                  <div class="custom-tree-node">
                    <div class="label" :title="node.label">
                      {{ node.label }}
                    </div>
                  </div>
                </template>
              </el-tree>
            </div>
          </ElScrollbar>
        </template>

        <div>
          <div class="table-tool mb-0">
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

          <el-table v-loading="loading" :data="dataList" stripe highlight-current-row border height="calc(100vh - 270px)" row-key="Id" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataList = $event">
            <el-table-column type="selection" width="45" align="center" fixed />
            <el-table-column label="申请编号" prop="Code" min-width="150" align="center" sortable="custom" show-overflow-tooltip fixed />
            <el-table-column label="标题" prop="Title" min-width="200" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="原料分类" prop="RawCategory" width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="原料编号" prop="RawCode" width="110" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="型号规格" prop="Spec" width="150" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="采购数量" prop="Quantity" width="110" align="center" sortable="custom">
              <template #default="{ row }">
                {{ row.Quantity?.toFixed(2) }}
              </template>
            </el-table-column>
            <el-table-column label="单位" prop="Unit" width="80" align="center" />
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
          <FaPagination class="mt-4" :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
        </div>
      </FaLayoutContainer>
    </div>

    <DialogDetail v-if="dialogDetailOption.visible" v-model="dialogDetailOption.visible" :data-id="dialogDetailOption.dataId" />
    <DialogExport v-if="exportOptions.visible" v-model="exportOptions.visible" :selected-ids="exportOptions.selectedIds" />
  </div>
</template>