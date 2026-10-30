<script setup lang="ts">
import api from '@/api'
import router from '@/router'
import { DatePickShortcuts } from '@/utils/const'
import dayjs from '@/utils/dayjs'
import DialogEdit from './components/DialogEdit/index.vue'

defineOptions({
  name: 'SysUserIndex',
})

const { auth } = useAppAuth()

const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

// 列表
const loading = ref(false)
const dataList = ref([])
const pageQuery = ref<any>({
  Name: '',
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
  api.post('api/SysUser/get/pagelist', {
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

// 切换状态
function onSwitchStatus(row: any) {
  const sourceData = !row.Status
  api.get('api/SysUser/switch/status', { params: { id: row.Id }, baseURL: '/mock/' }).then((res: any) => {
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

function onSwitchIsOM(row: any) {
  const sourceData = !row.IsOM
  api.get('api/SysUser/switch/isom', { params: { id: row.Id } }).then((res: any) => {
    if (res.Succeeded) {
      useFaToast().success(res.Data)
    }
    else {
      useFaToast().error(res.Data)
    }
  }).catch(() => {
    row.IsOM = sourceData
  })
}

function onSwitchIsMP(row: any) {
  const sourceData = !row.IsMP
  api.get('api/SysUser/switch/ismp', { params: { id: row.Id } }).then((res: any) => {
    if (res.Succeeded) {
      useFaToast().success(res.Data)
    }
    else {
      useFaToast().error(res.Data)
    }
  }).catch(() => {
    row.IsMP = sourceData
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
      api.delete('api/SysUser/Delete', { params: { ids: ids.join(',') } }).then((res: any) => {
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
orderByColumnMap.set('UpdatedDate1', 'UpdatedDate')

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

// --------多选 Dialog----------
const chooseBatchOption = ref({
  visible: false,
  dataId: 0,
  defaultCheckValue: [],
})

function onChooseBatch(row: any) {
  chooseBatchOption.value.dataId = row.Id
  chooseBatchOption.value.defaultCheckValue = row.RoleIdArray
  // const reCheckCorpId: any[] = []
  // dyFormData.value.dyItemList.forEach((item: any) => {
  //   reCheckCorpId.push(item.SiloId)
  // })
  // chooseBatchOption.value.defaultCheckValue = reCheckCorpId
  chooseBatchOption.value.visible = true
}

function onChooseBatchPick(val: Array<any>) {
  if (!val) {
    return
  }

  const newIds: any[] = []
  if (val) {
    val.forEach((item) => {
      newIds.push(item.Id)
    })
  }

  api.get('/api/SysUser/modify/role', { params: { id: chooseBatchOption.value.dataId, roleIds: newIds.join(',') } }).then((res: any) => {
    if (res.Succeeded) {
      useFaToast().success(res.Data)
      getDataList()
    }
    else {
      useFaToast().error(res.Data)
    }
  })
}

// --------多选 Dialog 结束----------
</script>

<template>
  <div>
    <FaPageMain>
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
          <li class="filter-item">
            <label>注册日期</label>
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

      <el-table v-loading="loading" class="my-4" :data="dataList" stripe highlight-current-row border height="calc(100vh - 310px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataList = $event">
        <el-table-column type="selection" align="center" :selectable="dataItemSelectable" fixed />
        <el-table-column label="手机号" prop="CellPhone" width="140" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="用户名" prop="UserName" min-width="180" align="left" sortable="custom" show-overflow-tooltip>
          <template #default="{ row }">
            {{ row.UserName }} <el-tag v-if="row.IsSuper" size="small" type="success">
              超级管理员
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="角色组" prop="RoleNames" min-width="140" align="center" sortable="custom">
          <template #default="{ row }">
            {{ row.RoleNames }}
            <el-button v-if="!row.IsSuper && (auth([`${router.currentRoute.value.meta.authPrefix}.edit`]))" type="text" @click="onChooseBatch(row)">
              <template #icon>
                <FaIcon name="i-ep:edit" />
              </template>
            </el-button>
          </template>
        </el-table-column>
        <el-table-column label="账号状态" prop="Status" sortable="custom" width="120" align="center">
          <template #default="{ row }">
            <el-switch v-model="row.Status" :disabled="row.IsSuper || !(auth([`${router.currentRoute.value.meta.authPrefix}.edit`]))" @change="onSwitchStatus(row)" />
          </template>
        </el-table-column>
        <el-table-column label="后台权限" prop="IsOM" sortable="custom" width="120" align="center">
          <template #default="{ row }">
            <el-switch v-model="row.IsOM" :disabled="row.IsSuper || !(auth([`${router.currentRoute.value.meta.authPrefix}.edit`]))" @change="onSwitchIsOM(row)" />
          </template>
        </el-table-column>
        <el-table-column label="移动端状态" prop="IsMP" sortable="custom" width="120" align="center">
          <template #default="{ row }">
            <el-switch v-model="row.IsMP" :disabled="row.IsSuper || !(auth([`${router.currentRoute.value.meta.authPrefix}.edit`]))" @change="onSwitchIsMP(row)" />
          </template>
        </el-table-column>
        <el-table-column label="最后登录时间" prop="LastLoginTime" :formatter="(_row, _column, cellValue, _index) => { return cellValue ? dayjs(cellValue).format('YYYY-MM-DD HH:mm') : '/'; }" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="注册时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm'); }" width="160" align="center" sortable="custom" show-overflow-tooltip />
        <el-table-column label="操作" width="140" align="center" fixed="right">
          <template #default="{ row }">
            <el-button v-show="!row.IsSuper" size="small" plain @click="onEdit(row.Id)">
              编辑
            </el-button>
          </template>
        </el-table-column>
      </el-table>
      <FaPagination :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
    </FaPageMain>

    <DialogEdit v-if="dialogEditOption.visible" v-model="dialogEditOption.visible" v-model:data-id="dialogEditOption.dataId" @ok="getDataList" />
    <ChooseSysUserRoleBatch v-if="chooseBatchOption.visible" v-model="chooseBatchOption.visible" v-model:default-check-value="chooseBatchOption.defaultCheckValue" title="快速修改角色 - 勾选新的角色" :search="{ Status: true }" @pick="onChooseBatchPick" />
  </div>
</template>
