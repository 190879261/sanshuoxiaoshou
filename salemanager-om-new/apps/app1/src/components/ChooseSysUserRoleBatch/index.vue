<script setup lang="ts">
import type { TableInstance } from 'element-plus'
import api from '@/api'
import dayjs from '@/utils/dayjs'
// import { getEnumOptions } from '@/utils/common'

defineOptions({
  name: 'ChooseSysUserRoleBatch',
})

const props = withDefaults(
  defineProps<{
    title?: string
    width?: string
    search?: any
    defaultCheckValue: Array<number>
  }>(),
  {
    title: '选择角色',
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
})

// const myOptions = ref({
//   flagOptions: [] as any,
// })

// 批量选择的
const selectionDataList = ref([])

onMounted(() => {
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
  api.post('api/SysRole/get/pagelist', fianlSearchQuery).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
      // myOptions.value.flagOptions = getEnumOptions(res.Extras.Enums, 'Flag')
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

// 排序字段映射
const orderByColumnMap = new Map<string, string>()
orderByColumnMap.set('FlagText', 'Flag')

// 批量选中
function selectionDataChange(val: any) {
  selectionDataList.value = val
}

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
          <!-- <div class="table-tool">
            <ul class="filter-container">
              <li class="filter-item">
                <label>出车状态</label>
                <el-select v-model="pageQuery.Flag" clearable placeholder="请选择" @change="currentChange()" @clear="delete pageQuery.Flag">
                  <el-option v-for="item in myOptions.flagOptions" :key="item.Value" :label="item.Label" :value="Number(item.Value)" />
                </el-select>
              </li>
              <li class="filter-item">
                <label>车牌号</label>
                <el-input v-model="pageQuery.PlantNum" clearable placeholder="请输入" @change="currentChange()" />
              </li>
              <li class="filter-item">
                <label>司机名称</label>
                <el-input v-model="pageQuery.SysUserName" clearable placeholder="请输入" @change="currentChange()" />
              </li>
              <li class="filter-item">
                <label>司机手机号</label>
                <el-input v-model="pageQuery.SysUserPhone" clearable placeholder="请输入" @change="currentChange()" />
              </li>
            </ul>
          </div> -->
          <!-- class="my-4" -->
          <el-table ref="tableRef" v-loading="loading" :data="dataList" stripe highlight-current-row border height="calc(100vh - 500px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataChange">
            <el-table-column type="selection" align="center" fixed />
            <el-table-column label="角色名称" prop="Name" min-width="160" align="left" sortable="custom" show-overflow-tooltip>
              <template #default="{ row }">
                {{ row.Name }}
                <el-tag v-if="row.IsSuper" type="success" size="small" effect="light">
                  超级管理组
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="状态" prop="Status" sortable="custom" width="100" align="center">
              <template #default="{ row }">
                <el-tag v-if="row.Status" type="success" size="small" effect="light">
                  正常
                </el-tag>
                <el-tag v-else type="danger" size="small" effect="light">
                  禁用
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="创建人" prop="CreatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="创建时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="修改人" prop="UpdatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="修改时间" prop="UpdatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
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
