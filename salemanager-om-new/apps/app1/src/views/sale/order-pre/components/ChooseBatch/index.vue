<script setup lang="ts">
import type { TableInstance } from 'element-plus'
import api from '@/api'
import { getEnumOptions } from '@/utils/common'
import dayjs from '@/utils/dayjs'

const props = withDefaults(
  defineProps<{
    title?: string
    width?: string
    search?: any
    defaultCheckValue: Array<number>
  }>(),
  {
    title: '选择',
    width: '60%',
    search: {},
    // defaultCheckValue: () => [],
  },
)

const emits = defineEmits<{
  pick: [data: any]
}>()

const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

const visible = defineModel<boolean>({
  default: false,
})

// 列表
const tableRef = useTemplateRef<TableInstance>('tableRef')
const loading = ref(false)
const dataList = ref([])

const pageQuery = ref<any>({
  Name: '',
})
const myOptions = ref({
  accepOptions: [] as any,
})

// 批量选择的
const selectionDataList = ref([])

onMounted(() => {
  // console.log('显示了', props)
  // selectionData.value.id = props.defaultCheckValue
  getDataList()
})

/**
 * 获取数据列表
 */
function getDataList() {
  loading.value = true
  // 合并搜索条件
  const fianlSearchQuery = {
    PageInfo: pageInfo.value,
    ...pageQuery.value,
    ...props.search,
  }
  api.post('api/Contract/get/pagelist', fianlSearchQuery).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount

      myOptions.value.accepOptions = getEnumOptions(res.Extras.Enums, 'AcceptType')
      setTableRowSelection()
    }
  })
}

// 还原选中的
function setTableRowSelection() {
  dataList.value.forEach((row: any) => {
    if (props.defaultCheckValue.includes(row.Id)) {
      nextTick(() => {
        tableRef.value!.toggleRowSelection(row, true)
      })
    }
  })
}

// 批量选中
function selectionDataChange(val: any) {
  selectionDataList.value = val
}

// 排序字段映射
const orderByColumnMap = new Map<string, string>()
orderByColumnMap.set('FlagText', 'Flag')

function onPick() {
  if (selectionDataList.value) {
    emits('pick', selectionDataList.value)
  }
  onCancel()
}

function onCancel() {
  visible.value = false
}
</script>

<template>
  <div>
    <el-dialog v-model="visible" :title="title" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <div class="dialog-border">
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
                <label>状态</label>
                <el-select v-model="pageQuery.Flag" clearable placeholder="请选择" @change="currentChange()" @clear="delete pageQuery.Flag">
                  <el-option v-for="item in myOptions.accepOptions" :key="item.Value" :label="item.Label" :value="Number(item.Value)" />
                </el-select>
              </li>
            </ul>
          </div>

          <el-table ref="tableRef" v-loading="loading" class="my-4" :data="dataList" stripe highlight-current-row border height="calc(100vh - 500px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataChange">
            <el-table-column type="selection" align="center" fixed />
            <el-table-column label="Id" prop="Id" width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="派车单号" prop="DispatchNo" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="手机号" prop="CarSysUserPhone" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="订单编号" prop="OrderNo" min-width="160" align="center" sortable="custom" show-overflow-tooltip>
              <template #default="{ row }">
                {{ row.OrderNo }}
                <el-tag v-if="row.OrderIsDone" type="success" size="small" effect="light">
                  已完成
                </el-tag>
                <el-tag v-if="row.Flag === 1" size="small" type="danger" effect="light">
                  已作废
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="订单名称" prop="OrderName" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="装货重量(吨)" prop="LoadNum" min-width="140" header-align="center" align="right" sortable="custom" show-overflow-tooltip />
            <el-table-column label="创建人" prop="CreatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="创建时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="状态" prop="Flag" width="100" align="center" fixed="right">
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
            <!-- <el-table-column label="操作" width="160" align="center" fixed="right">
              <template #default="{ row }">
                <el-button size="small" plain
                  @click="router.push({ name: router.currentRoute.value.meta.editPageName as string as string, params: { id: row.Id } })">
                  编辑
                </el-button>
                <el-button type="primary" size="small" plain
                  @click="router.push({ name: router.currentRoute.value.meta.showPageName as string, params: { id: row.Id } })">
                  详情
                </el-button>
              </template>
            </el-table-column> -->
          </el-table>
          <FaPagination :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
        </div>
      </template>
      <template #footer>
        <ElButton size="large" @click="onCancel">
          取消
        </ElButton>
        <ElButton type="primary" size="large" @click="onPick">
          确定
        </ElButton>
      </template>
    </el-dialog>
  </div>
</template>
