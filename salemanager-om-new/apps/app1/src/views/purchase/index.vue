<script setup lang="ts">
import dayjs from 'dayjs'
import api from '@/api'
import router from '@/router'
import { TreeEleProps, DatePickShortcuts } from '@/utils/const'
import DialogContentEdit from './components/DialogContentEdit/index.vue'
import DialogDetail from './components/DialogDetail/index.vue'

defineOptions({
  name: 'PurchaseRequestIndex',
})

const { auth } = useAppAuth()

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

// 树节点点击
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

// 刷新树数据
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

const pageQuery = ref<any>({
  SupplierName: '',
  Status: null as number | null,
  CategoryId: 0,
})

const statusOptions = [
  { label: '审批中', value: 1 },
  { label: '审批通过', value: 2 },
  { label: '审批不通过', value: 3 },
  { label: '已删除', value: 4 },
]

/**
 * 已删除的单据只能查看详情
 */
function isDeletedRow(row: any) {
  return row.Status === 4
}

/**
 * 获取数据列表
 */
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

// --------编辑Dialog----------

const dialogContentEditOption = ref({
  visible: false,
  dataId: 0,
})

function onItemEdit(id: number) {
  dialogContentEditOption.value.dataId = id
  dialogContentEditOption.value.visible = true
}

function onItemDelete(row: any) {
  useFaModal().confirm({
    title: '删除确认',
    content: `确定要删除【${row.Code}】采购申请吗？此操作不可恢复！`,
    onConfirm: () => {
      api.delete('api/PurchaseRequest/delete', { params: { ids: row.Id } }).then((res: any) => {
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

// --------详情Dialog----------

const dialogDetailOption = ref({
  visible: false,
  dataId: 0,
})

function onItemDetail(id: number) {
  dialogDetailOption.value.dataId = id
  dialogDetailOption.value.visible = true
}

// --------审批----------

function onApprovePass(row: any) {
  useFaModal().confirm({
    title: '确认信息',
    content: `确定要批准【${row.Code}】采购申请吗？`,
    onConfirm: () => {
      api.get('api/PurchaseRequest/approve/pass', { params: { id: row.Id, opinion: '' } }).then((res: any) => {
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

function onApproveReject(row: any) {
  useFaModal().confirm({
    title: '确认信息',
    content: `确定要不批准【${row.Code}】采购申请吗？`,
    onConfirm: () => {
      api.get('api/PurchaseRequest/approve/reject', { params: { id: row.Id, opinion: '' } }).then((res: any) => {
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

// 排序字段映射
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
                <template #default="{ node }">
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
                <label>供应商</label>
                <el-input v-model="pageQuery.SupplierName" clearable placeholder="请输入供应商名称" @change="currentChange()" />
              </li>
              <li class="filter-item">
                <label>状态</label>
                <el-select v-model="pageQuery.Status" clearable placeholder="请选择状态" @change="currentChange()" @clear="pageQuery.Status = null">
                  <el-option v-for="item in statusOptions" :key="item.value" :label="item.label" :value="item.value" />
                </el-select>
              </li>
              <li class="filter-item">
                <label>申请时间</label>
                <el-date-picker v-model="searchRangeDate" type="daterange" range-separator="至" start-placeholder="开始日期" end-placeholder="结束日期" value-format="YYYY-MM-DD" :shortcuts="DatePickShortcuts" @change="searchDateChange" />
              </li>
            </ul>
            <div class="btn-container">
              <el-button type="primary" @click="onItemEdit(0)">
                <template #icon>
                  <FaIcon name="i-ep:plus" />
                </template>
                添加
              </el-button>
            </div>
          </div>

          <el-table v-loading="loading" :data="dataList" stripe highlight-current-row border height="calc(100vh - 270px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)">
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
            <el-table-column label="备注" prop="Remark" min-width="150" align="left" show-overflow-tooltip />
            <el-table-column label="状态" prop="StatusName" width="100" align="center" sortable="custom" fixed="right">
              <template #default="{ row }">
                <el-tag :type="row.Status === 1 ? 'warning' : row.Status === 2 ? 'success' : row.Status === 4 ? 'info' : 'danger'">
                  {{ row.StatusName }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="操作" width="220" align="center" fixed="right">
              <template #default="{ row }">
                <el-dropdown trigger="click">
                  <el-button type="primary" size="small" plain>
                    操作
                    <el-icon class="el-icon--right">
                      <FaIcon name="i-ep:arrow-down" />
                    </el-icon>
                  </el-button>
                  <template #dropdown>
                    <el-dropdown-menu>
                      <el-dropdown-item v-if="!isDeletedRow(row) && auth([`${router.currentRoute.value.meta.authPrefix}.edit`])" @click="onItemEdit(row.Id)">
                        <el-button type="primary" size="small" plain>
                          修改
                        </el-button>
                      </el-dropdown-item>
                      <el-dropdown-item v-if="!isDeletedRow(row) && auth([`${router.currentRoute.value.meta.authPrefix}.delete`])" @click="onItemDelete(row)">
                        <el-button type="danger" size="small" plain>
                          删除
                        </el-button>
                      </el-dropdown-item>
                      <el-dropdown-item v-if="!isDeletedRow(row) && auth([`${router.currentRoute.value.meta.authPrefix}.approve-pass`])" :disabled="row.Status !== 1" @click="onApprovePass(row)">
                        <el-button type="success" size="small" plain :disabled="row.Status !== 1">
                          批准
                        </el-button>
                      </el-dropdown-item>
                      <el-dropdown-item v-if="!isDeletedRow(row) && auth([`${router.currentRoute.value.meta.authPrefix}.approve-reject`])" :disabled="row.Status !== 1" @click="onApproveReject(row)">
                        <el-button type="warning" size="small" plain :disabled="row.Status !== 1">
                          不批
                        </el-button>
                      </el-dropdown-item>
                      <el-dropdown-item v-if="auth([`${router.currentRoute.value.meta.authPrefix}.show`])" @click="onItemDetail(row.Id)">
                        <el-button type="info" size="small" plain>
                          详情
                        </el-button>
                      </el-dropdown-item>
                    </el-dropdown-menu>
                  </template>
                </el-dropdown>
              </template>
            </el-table-column>
          </el-table>
          <FaPagination class="mt-4" :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
        </div>
      </FaLayoutContainer>
    </div>

    <DialogContentEdit v-if="dialogContentEditOption.visible" v-model="dialogContentEditOption.visible" :data-id="dialogContentEditOption.dataId" @ok="getDataList()" />
    <DialogDetail v-if="dialogDetailOption.visible" v-model="dialogDetailOption.visible" :data-id="dialogDetailOption.dataId" />
  </div>
</template>