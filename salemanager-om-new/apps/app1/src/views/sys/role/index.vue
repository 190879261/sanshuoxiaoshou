<script setup lang="ts">
import api from '@/api'
import router from '@/router'
// import { DatePickShortcuts } from '@/utils/const'
import dayjs from '@/utils/dayjs'
import DialogEdit from './components/DialogEdit/index.vue'
import PermitModify from './components/PermitModify/index.vue'

defineOptions({
  name: 'SysRoleIndex',
})

const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

// 列表
const loading = ref(false)
const dataList = ref([])
const pageQuery = ref<any>({
  Name: '',
})

// 搜索时间
// const searchRangeDate = ref([])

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
  api.post('api/SysRole/get/pagelist', {
    PageInfo: pageInfo.value,
    ...pageQuery.value,
  }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
    }
  })
}

// 删除
function onDelete() {
  const ids: number[] = []
  let hasSuper = false
  selectionDataList.value.forEach((item: any) => {
    ids.push(item.Id)
    if (item.IsSuper) hasSuper = true
  })
  if (ids.length < 1) {
    useFaToast().warning('请先选择需要删除的数据！')
    return
  }
  if (hasSuper) {
    useFaToast().warning('超级管理员组不可删除')
    return
  }
  useFaModal().confirm({
    title: '确认信息',
    content: '确定要删除吗？',
    onConfirm: () => {
      api.delete('api/SysRole/Delete', { params: { ids: ids.join(',') } }).then((res: any) => {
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
orderByColumnMap.set('UpdatedDate1', 'UpdatedDate')

// 每行数据是否可选
function dataItemSelectable(row: any) {
  return !row.IsSuper
}

// --------编辑Dialog----------

const dialogEditOption = ref({
  visible: false,
  dataId: 0,
})

function onEdit(id: number) {
  dialogEditOption.value.dataId = id
  dialogEditOption.value.visible = true
}

// --------编辑Dialog 结束----------

// --------权限编辑Dialog----------

const dialogPermitEditOption = ref({
  visible: false,
  dataId: 0,
})

function onEditPermit(id: number) {
  dialogPermitEditOption.value.dataId = id
  dialogPermitEditOption.value.visible = true
}

// --------权限编辑Dialog 结束----------
</script>

<template>
  <div>
    <FaPageMain>
      <div class="table-tool">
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

      <el-table v-loading="loading" class="my-4" :data="dataList" stripe highlight-current-row border height="calc(100vh - 270px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataList = $event">
        <el-table-column type="selection" align="center" :selectable="dataItemSelectable" fixed />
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
        <el-table-column label="修改人" prop="UpdatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="创建时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="修改时间" prop="UpdatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column v-auth="`${router.currentRoute.value.meta.authPrefix}.edit`" label="操作" width="180" align="center" fixed="right">
          <template #default="{ row }">
            <el-button v-if="!row.IsSuper" type="primary" size="small" plain @click="onEditPermit(row.Id)">
              权限设置
            </el-button>
            <el-button v-show="!row.IsSuper" size="small" plain @click="onEdit(row.Id)">
              编辑
            </el-button>
          </template>
        </el-table-column>
      </el-table>
      <FaPagination :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
    </FaPageMain>

    <DialogEdit v-if="dialogEditOption.visible" v-model="dialogEditOption.visible" v-model:data-id="dialogEditOption.dataId" @ok="getDataList" />
    <PermitModify v-if="dialogPermitEditOption.visible" v-model="dialogPermitEditOption.visible" v-model:data-id="dialogPermitEditOption.dataId" />
  </div>
</template>