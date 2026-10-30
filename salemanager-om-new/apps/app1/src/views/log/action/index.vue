<script setup lang="ts">
import api from '@/api'
import router from '@/router'
import { getEnumOptions } from '@/utils/common'
import { DatePickShortcuts } from '@/utils/const'
import dayjs from '@/utils/dayjs'

defineOptions({
  name: 'LogActionIndex',
})

const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

// 列表
const loading = ref(false)
const dataList = ref([])
const pageQuery = ref<any>({
  Name: '',
})
const myOptions = ref({
  typeOptions: [] as any,
  clientTypeOptions: [] as any,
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
  api.post('/api/LogAction/get/pagelist', {
    PageInfo: pageInfo.value,
    ...pageQuery.value,
  }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
      myOptions.value.typeOptions = getEnumOptions(res.Extras.Enums, 'Type')
      myOptions.value.clientTypeOptions = getEnumOptions(res.Extras.Enums, 'ClientType')
    }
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
    title: '确认信息',
    content: '确定要删除吗？',
    onConfirm: () => {
      api.delete('api/LogAction/Delete', { params: { ids: ids.join(',') } }).then((res: any) => {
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
function dataItemSelectable(_row: any) {
  // 禁用:false，启用：true
  return true
}

// 排序字段映射
const orderByColumnMap = new Map<string, string>()
orderByColumnMap.set('TypeName', 'Type')
</script>

<template>
  <div>
    <FaPageMain>
      <div class="table-tool">
        <ul class="filter-container">
          <li class="filter-item">
            <label>客户端类型</label>
            <el-select v-model="pageQuery.ClientType" clearable placeholder="请选择" @change="currentChange()" @clear="delete pageQuery.ClientType">
              <el-option v-for="item in myOptions.clientTypeOptions" :key="item.Value" :label="item.Label" :value="Number(item.Value)" />
            </el-select>
          </li>
          <li class="filter-item">
            <label>操作类型</label>
            <el-select v-model="pageQuery.Type" clearable placeholder="请选择" @change="currentChange()" @clear="delete pageQuery.Type">
              <el-option v-for="item in myOptions.typeOptions" :key="item.Value" :label="item.Label" :value="Number(item.Value)" />
            </el-select>
          </li>
          <li class="filter-item">
            <label>操作人</label>
            <el-input v-model="pageQuery.CreatedUserName" clearable placeholder="请输入" @change="currentChange()" />
          </li>
          <li class="filter-item">
            <label>操作时间</label>
            <el-date-picker v-model="searchRangeDate" type="daterange" range-separator="至" start-placeholder="开始日期" end-placeholder="结束日期" value-format="YYYY-MM-DD" :shortcuts="DatePickShortcuts" @change="searchDateChange" />
          </li>
        </ul>
        <div class="btn-container">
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
        <el-table-column label="客户端类型" prop="ClientType" width="140" align="center" sortable="custom" show-overflow-tooltip>
          <template #default="{ row }">
            <el-tag v-if="row.ClientType === 1" type="success">
              {{ row.ClientTypeName }}
            </el-tag>
            <el-tag v-else-if="row.ClientType === 2" type="warning">
              {{ row.ClientTypeName }}
            </el-tag>
            <el-tag v-else-if="row.ClientType === 3" type="primary">
              {{ row.ClientTypeName }}
            </el-tag>
            <el-tag v-else>
              {{ row.ClientTypeName }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作类型" prop="Type" width="120" align="center" sortable="custom" show-overflow-tooltip>
          <template #default="{ row }">
            <el-tag v-if="row.Type === 1" type="success">
              {{ row.TypeName }}
            </el-tag>
            <el-tag v-else-if="row.Type === 2" type="warning">
              {{ row.TypeName }}
            </el-tag>
            <el-tag v-else-if="row.Type === 3" type="danger">
              {{ row.TypeName }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm:ss') }" width="180" align="left" sortable="custom" show-overflow-tooltip />
        <el-table-column label="操作人" prop="CreatedUserName" width="120" align="left" sortable="custom" show-overflow-tooltip />
        <el-table-column label="操作位置" prop="Local" width="280" align="left" sortable="custom" show-overflow-tooltip />
        <el-table-column label="操作内容" prop="Content" min-width="300" align="left" show-overflow-tooltip />
      </el-table>
      <FaPagination :page="pageInfo.PageIndex" :size="50" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
    </FaPageMain>
  </div>
</template>
