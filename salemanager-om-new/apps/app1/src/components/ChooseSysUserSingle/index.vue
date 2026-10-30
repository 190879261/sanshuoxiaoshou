<script setup lang="ts">
import api from '@/api'
import dayjs from '@/utils/dayjs'
// import { getEnumOptions } from '@/utils/common'

defineOptions({
  name: 'ChooseSysUserSingle',
})

const props = withDefaults(
  defineProps<{
    title?: string
    width?: string
    search?: any
    defaultCheckValue: number
  }>(),
  {
    title: '选择用户',
    width: '60%',
    search: {},
    // defaultCheckValue: 0,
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
const loading = ref(false)
const dataList = ref([])
const pageQuery = ref<any>({
  Name: '',
})
// const myOptions = ref({
//   categoryOptions: [] as any,
// })

// 列表勾选数据
const selectionData = ref({
  data: {},
  id: 0,
})

onMounted(() => {
  selectionData.value.id = props.defaultCheckValue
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
  api.post('api/SysUser/get/pagelist', fianlSearchQuery).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
      // myOptions.value.categoryOptions = getEnumOptions(res.Extras.Enums, 'CategoryType')
    }
  })
}

// 行点击事件
function tableCurrentChange(row: any) {
  if (!row) {
    return
  }
  selectionData.value.id = row.Id
  selectionData.value.data = row
}

// 排序字段映射
const orderByColumnMap = new Map<string, string>()
orderByColumnMap.set('FlagText', 'Flag')

function onPick() {
  if (selectionData.value.data) {
    emits('pick', selectionData.value.data)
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
                <label>手机号</label>
                <el-input v-model="pageQuery.CellPhone" clearable placeholder="请输入" @change="currentChange()" />
              </li>
              <li class="filter-item">
                <label>角色组</label>
                <el-input v-model="pageQuery.RoleNames" clearable placeholder="请输入" @change="currentChange()" />
              </li>
            </ul>
          </div>

          <el-table v-loading="loading" class="my-4" :data="dataList" stripe highlight-current-row border height="calc(100vh - 500px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @current-change="tableCurrentChange">
            <el-table-column label="" width="35" align="center" fixed="left">
              <template #default="{ row }">
                <el-radio v-model="selectionData.id" :label="row.Id" />
              </template>
            </el-table-column>
            <el-table-column label="手机号" prop="CellPhone" width="140" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="用户名" prop="UserName" min-width="180" align="left" sortable="custom" show-overflow-tooltip>
              <template #default="{ row }">
                {{ row.UserName }} <el-tag v-if="row.IsSuper" size="small" type="success">
                  超级管理员
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="角色组" prop="RoleNames" min-width="140" align="center" sortable="custom" />
            <el-table-column label="账号状态" prop="Status" sortable="custom" width="120" align="center">
              <template #default="{ row }">
                <el-switch v-model="row.Status" disabled />
              </template>
            </el-table-column>
            <el-table-column label="后台权限" prop="IsOM" sortable="custom" width="120" align="center">
              <template #default="{ row }">
                <el-switch v-model="row.IsOM" disabled />
              </template>
            </el-table-column>
            <el-table-column label="移动端状态" prop="IsMP" sortable="custom" width="120" align="center">
              <template #default="{ row }">
                <el-switch v-model="row.IsMP" disabled />
              </template>
            </el-table-column>
            <el-table-column label="最后登录时间" prop="LastLoginTime" :formatter="(_row, _column, cellValue, _index) => { return cellValue ? dayjs(cellValue).format('YYYY-MM-DD HH:mm') : '/'; }" width="160" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="注册时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm'); }" width="160" align="center" sortable="custom" show-overflow-tooltip />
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
