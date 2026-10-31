<script setup lang="ts">
import dayjs from 'dayjs'
import api from '@/api'
import router from '@/router'
import { DatePickShortcuts } from '@/utils/const'
import DialogContentEdit from './components/DialogContentEdit/index.vue'
import DialogDetail from './components/DialogDetail/index.vue'

defineOptions({
  name: 'PurchaseRequestIndex',
})

const { auth } = useAppAuth()

// ------------------------------------------------ 列表 ------------------------------------------------

const loading = ref(false)
const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

// 搜索时间
const searchRangeDate = ref([])

// 列表
const dataList = ref([])

const pageQuery = ref<any>({
  SupplierName: '',
  Status: null as PurchaseStatusEnum | null,
})

// 采购方式选项
const purchaseMethodOptions = [
  { label: '自采', value: 1 },
  { label: '供应', value: 2 },
]

// 状态选项
const statusOptions = [
  { label: '审批中', value: 1 },
  { label: '审批通过', value: 2 },
  { label: '审批不通过', value: 3 },
]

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

// 日期范围搜索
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

// --------编辑Dialog 结束----------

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

// --------审批 结束----------

// 排序字段映射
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

      <el-table v-loading="loading" class="my-4" :data="dataList" stripe highlight-current-row border height="calc(100vh - 310px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)">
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
        <el-table-column label="备注" prop="Remark" min-width="150" align="left" show-overflow-tooltip />
        <el-table-column label="状态" prop="StatusName" width="100" align="center" sortable="custom" fixed="right">
          <template #default="{ row }">
            <el-tag :type="row.Status === 1 ? 'warning' : row.Status === 2 ? 'success' : 'danger'">
              {{ row.StatusName }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="180" align="center" fixed="right">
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
                  <el-dropdown-item v-if="row.Status === 1 && auth([`${router.currentRoute.value.meta.authPrefix}.approve-pass`])" @click="onApprovePass(row)">
                    <el-button type="success" size="small" plain>
                      批准
                    </el-button>
                  </el-dropdown-item>
                  <el-dropdown-item v-if="row.Status === 1 && auth([`${router.currentRoute.value.meta.authPrefix}.approve-reject`])" @click="onApproveReject(row)">
                    <el-button type="danger" size="small" plain>
                      不批
                    </el-button>
                  </el-dropdown-item>
                  <el-dropdown-item @click="onItemDetail(row.Id)">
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

    <DialogContentEdit v-if="dialogContentEditOption.visible" v-model="dialogContentEditOption.visible" :data-id="dialogContentEditOption.dataId" @ok="getDataList()" />
    <DialogDetail v-if="dialogDetailOption.visible" v-model="dialogDetailOption.visible" :data-id="dialogDetailOption.dataId" />
  </div>
</template>