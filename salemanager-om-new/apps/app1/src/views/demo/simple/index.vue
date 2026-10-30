<script setup lang="ts">
import api from '@/api'
import router from '@/router'
import { getEnumOptions } from '@/utils/common'
import { DatePickShortcuts } from '@/utils/const'
import dayjs from '@/utils/dayjs'
import DialogEdit from './components/DialogEdit/index.vue'

defineOptions({
  name: 'Contract2Index',
})

const { auth } = useAppAuth()
const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

// 列表
const loading = ref(false)
const dataList = ref([])
const pageQuery = ref<any>({
  Name: '',
})
const myOptions = ref({
  flagOptions: [] as any,
})

// 搜索时间
const searchRangeDate = ref([])

// 批量选择的
const selectionDataList = ref([])

/**
 * 页面加载
 */
onMounted(() => {
  getDataList()
})

/**
 * 获取数据列表
 */
function getDataList() {
  loading.value = true
  api.post('api/Contract/get/pagelist', {
    PageInfo: pageInfo.value,
    ...pageQuery.value,
  }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
      myOptions.value.flagOptions = getEnumOptions(res.Extras.Enums, 'Flag')
    }
  })
}

// 切换状态
function onSwitchStatus(row: any) {
  const sourceData = !row.Status
  api.get('api/Contract/switch/status', { params: { id: row.Id } }).then((res: any) => {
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
      api.delete('api/Contract/Delete', { params: { ids: ids.join(',') } }).then((res: any) => {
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
    pageQuery.value.CreatedTime = ''
    currentChange()
  }
  else {
    if (val.length === 2) {
      pageQuery.value.CreatedTime = `${val[0]};${val[1]}`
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

// // --------编辑Dialog----------

const dialogEditOption = ref({
  visible: false,
  dataId: 0,
})

function onEdit(id: number) {
  dialogEditOption.value.dataId = id
  dialogEditOption.value.visible = true
}

// // --------编辑Dialog 结束----------
</script>

<template>
  <div>
    <FaPageMain>
      <div class="table-tool">
        <ul class="filter-container">
          <li class="filter-item">
            <label>编号</label>
            <el-input v-model="pageQuery.Code" clearable placeholder="请输入" @change="currentChange()" />
          </li>
          <li class="filter-item">
            <label>名称</label>
            <el-input v-model="pageQuery.Name" clearable placeholder="请输入" @change="currentChange()" />
          </li>
          <li class="filter-item">
            <label>业务状态</label>
            <el-select v-model="pageQuery.Flag" clearable placeholder="请选择" @change="currentChange()" @clear="delete pageQuery.Flag">
              <el-option v-for="item in myOptions.flagOptions" :key="item.Value" :label="item.Label" :value="Number(item.Value)" />
            </el-select>
          </li>
          <li class="filter-item">
            <label>可选可填</label>
            <el-select v-model="pageQuery.Company" filterable allow-create default-first-option clearable placeholder="请选择或输入" @change="currentChange()" @clear="delete pageQuery.CarType">
              <el-option label="AAAAAA" value="AAAAAA" />
              <el-option label="BBBBBB" value="BBBBBB" />
              <el-option label="CCCCCC" value="CCCCCC" />
            </el-select>
          </li>
          <li class="filter-item">
            <label>创建时间</label>
            <el-date-picker v-model="searchRangeDate" type="daterange" range-separator="至" start-placeholder="开始日期" end-placeholder="结束日期" value-format="YYYY-MM-DD" :shortcuts="DatePickShortcuts" @change="searchDateChange" />
          </li>
        </ul>
        <div class="btn-container">
          <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.add`" type="primary" @click="onEdit(0)">
            <template #icon>
              <FaIcon name="i-ep:plus" />
            </template>
            添加
          </el-button>
          <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.delete`" type="danger" @click="onDelete">
            <template #icon>
              <FaIcon name="i-ep:delete" />
            </template>
            删除
          </el-button>
        </div>
      </div>

      <el-table v-loading="loading" class="my-4" :data="dataList" stripe highlight-current-row border height="calc(100vh - 300px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataList = $event">
        <el-table-column type="selection" align="center" :selectable="dataItemSelectable" fixed />
        <el-table-column label="合同编号" prop="Code" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="合同名称" prop="Name" min-width="180" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="合同类型" prop="CTypeName" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="签订时间" prop="SignDate" :formatter="(_row, _column, cellValue, _index) => { return cellValue ? dayjs(cellValue).format('YYYY-MM-DD HH:mm') : '' }" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="金额(元)" prop="Value" min-width="140" header-align="center" align="right" sortable="custom" show-overflow-tooltip />
        <el-table-column label="状态" prop="Status" sortable="custom" width="100" align="center">
          <template #default="{ row }">
            <el-switch v-model="row.Status" :disabled="!(auth([`${router.currentRoute.value.meta.authPrefix}.edit`]))" @change="onSwitchStatus(row)" />
          </template>
        </el-table-column>
        <el-table-column label="业务状态" prop="Flag" width="100" align="center" fixed="right">
          <template #default="{ row }">
            <el-tag v-if="row.Flag === 0" type="success" size="small" effect="light">
              正常
            </el-tag>
            <el-tag v-else-if="row.Flag === 1" size="small" type="danger" effect="light">
              已作废
            </el-tag>
            <el-tag v-else size="small" type="info" effect="light">
              未知状态
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="备注" prop="Remar" min-width="140" align="center" show-overflow-tooltip />
        <el-table-column label="创建人" prop="CreatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="创建时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="修改人" prop="UpdatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="修改时间" prop="UpdatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="操作" width="140" align="center" fixed="right">
          <template #default="{ row }">
            <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.edit`" type="primary" size="small" plain @click="onEdit(row.Id)">
              编辑
            </el-button>
          </template>
        </el-table-column>
      </el-table>
      <FaPagination :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
      <DialogEdit v-if="dialogEditOption.visible" v-model="dialogEditOption.visible" v-model:data-id="dialogEditOption.dataId" @ok="getDataList" />
    </FaPageMain>
  </div>
</template>
