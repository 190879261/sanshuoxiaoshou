<script setup lang="ts">
import dayjs from 'dayjs'
// import { getEnumOptions } from '@/utils/common'
// import dayjs from '@/utils/dayjs'
import api from '@/api'
import router from '@/router'
import { TreeEleProps } from '@/utils/const'
import DialogCategoryEdit from './components/DialogCategoryEdit/index.vue'
import DialogItemEdit from './components/DialogItemEdit/index.vue'

defineOptions({
  name: 'SysDirectoryCategoryIndex',
})

const { auth } = useAppAuth()

// ------------------------------------------------ 左侧树形目录 ------------------------------------------------

const loading = ref(false)
const searchTreeTitle = ref<string>('')
const treeListData = ref<any>()
const formData = ref<any>({ Id: 0 })

function getTreeList() {
  formData.value = {}
  loading.value = true
  api.get('api/SysDirectoryCategory/get/tree', { params: { search: searchTreeTitle.value } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      res.Data ??= []
      treeListData.value = res.Data
      // if (res.Data.length > 0) {
      //   formData.value = res.Data[0]
      // }
    }
  })
}

// 删除
function onCategoryDelete(row: any) {
  useFaModal().confirm({
    title: '确认信息',
    content: `确定删除【${row.Name}】吗？同时会删除该数据下的所有子数据`,
    onConfirm: () => {
      api.delete('api/SysDirectoryCategory/Delete', { params: { id: row.Id } }).then((res: any) => {
        if (res.Succeeded) {
          useFaToast().success(res.Data)
          getTreeList()
        }
        else {
          useFaToast().error(res.Data)
        }
      })
    },
    onCancel: () => {},
  })
}

// --------编辑Dialog----------

const dialogCategoryEditOption = ref({
  visible: false,
  parentId: 0,
  dataId: 0,
})

function onCategoryEdit(id: number, pid: number) {
  dialogCategoryEditOption.value.parentId = pid
  dialogCategoryEditOption.value.dataId = id
  dialogCategoryEditOption.value.visible = true
}

// --------编辑Dialog 结束----------

// ------------------------------------------------ 左侧树形目录 end ------------------------------------------------

// ------------------------------------------------ 右侧列表 ------------------------------------------------

const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

// 批量选择的
const selectionDataList = ref([])
// 列表
const dataList = ref([])
const pageQuery = ref<any>({
  PageInfo: {
    PageIndex: 1,
    PageSize: 20,
    OrderBy: 'Id DESC',
  },
  Name: '',
})

/**
 * 获取数据列表
 */
function getDataList() {
  api.post('api/SysDirectoryItem/get/pagelist', {
    PageInfo: pageInfo.value,
    ...pageQuery.value,
  }).then((res: any) => {
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
    }
  })
}

// 切换状态
function onSwitchStatus(row: any) {
  const sourceData = !row.Status
  api.get('api/SysDirectoryItem/switch/status', { params: { id: row.Id } }).then((res: any) => {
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

// 每行数据是否可选
function dataItemSelectable(row: any) {
  // 禁用:false，启用：true
  return !row.IsSuper
}

// 排序字段映射
const orderByColumnMap = new Map<string, string>()
orderByColumnMap.set('CTypeName', 'CType')

// 删除
function onItemDelete(id?: number) {
  const ids: number[] = []
  if (id) {
    ids.push(id)
  }
  else {
    selectionDataList.value.forEach((item: any) => {
      ids.push(item.Id)
    })
  }
  if (ids.length < 1) {
    useFaToast().warning('请先选择需要删除的数据！')
    return
  }
  useFaModal().confirm({
    title: '确认信息',
    content: '确定要删除吗？',
    onConfirm: () => {
      api.delete('api/SysDirectoryItem/Delete', { params: { ids: ids.join(',') } }).then((res: any) => {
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

// --------编辑Dialog----------

const dialogItemEditOption = ref({
  visible: false,
  categoryId: 0,
  dataId: 0,
})

function onItemEdit(id: number) {
  dialogItemEditOption.value.categoryId = formData.value.Id
  dialogItemEditOption.value.dataId = id
  dialogItemEditOption.value.visible = true
}

// --------编辑Dialog 结束----------

// ------------------------------------------------ 右侧列表 end ------------------------------------------------

// 树节点点击
function onTreeNodeClick(data: any) {
  formData.value = data
  pageQuery.value.CategoryId = data.Id
  currentChange()
}

onMounted(() => {
  getTreeList()
})
</script>

<template>
  <div class="flex flex-col h-full w-full absolute">
    <div>
      <FaLayoutContainer>
        <template #leftSide>
          <ElButtonGroup class="inline-flex w-full">
            <ElButton type="primary" class="w-full" @click="onCategoryEdit(0, 0)">
              新增字典
            </ElButton>
            <ElButton @click="getTreeList()">
              <template #icon>
                <FaIcon name="i-ep:refresh" />
              </template>
            </ElButton>
          </ElButtonGroup>
          <ElInput v-model="searchTreeTitle" placeholder="请输入名称或编码筛选" clearable class="mx-[0] my-[15px]" @change="getTreeList()" />
          <ElScrollbar>
            <div class="myTree-new">
              <el-tree :data="treeListData" :props="TreeEleProps" empty-text="暂无数据" :expand-on-click-node="false" default-expand-all @node-click="onTreeNodeClick">
                <template #default="{ node, data }">
                  <div class="custom-tree-node">
                    <div class="label" :title="node.label">
                      {{ node.label }}
                    </div>
                    <div class="code">
                      {{ data.Code }}
                    </div>
                    <div class="actions">
                      <ElButtonGroup>
                        <ElButton type="primary" plain size="default" @click="onCategoryEdit(0, data.Id)">
                          <template #icon>
                            <FaIcon name="i-ep:plus" />
                          </template>
                        </ElButton>
                        <ElButton type="info" plain size="default" @click="onCategoryEdit(data.Id, data.parentId)">
                          <template #icon>
                            <FaIcon name="i-ep:edit" />
                          </template>
                        </ElButton>
                        <ElButton type="danger" plain size="default" @click="onCategoryDelete(data)">
                          <template #icon>
                            <FaIcon name="i-ep:delete" />
                          </template>
                        </ElButton>
                      </ElButtonGroup>
                    </div>
                  </div>
                </template>
              </el-tree>
            </div>
          </ElScrollbar>
        </template>

        <div v-if="formData.Id">
          <ElSpace wrap>
            <ElButton v-auth="`${router.currentRoute.value.meta.authPrefix}.add`" type="primary" @click="onItemEdit(0)">
              <template #icon>
                <FaIcon name="i-ep:plus" />
              </template>
            </ElButton>
            <ElButton v-auth="`${router.currentRoute.value.meta.authPrefix}.delete`" type="danger" @click="onItemDelete()">
              <template #icon>
                <FaIcon name="i-ep:delete" />
              </template>
            </ElButton>
            <el-input v-model="pageQuery.Name" clearable placeholder="请输入关键词筛选字典项" class="w-[200px]" @change="currentChange()" />
          </ElSpace>

          <div class="mt-2">
            <el-table v-loading="loading" class="my-4" :data="dataList" stripe highlight-current-row border height="calc(100vh - 270px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataList = $event">
              <el-table-column type="selection" align="center" :selectable="dataItemSelectable" fixed />
              <el-table-column label="名称" prop="Name" min-width="240" align="left" sortable="custom" show-overflow-tooltip />
              <el-table-column label="键值" prop="Value" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="状态" prop="Status" sortable="custom" width="100" align="center">
                <template #default="{ row }">
                  <el-switch v-model="row.Status" :disabled="!(auth([`${router.currentRoute.value.meta.authPrefix}.edit`]))" @change="onSwitchStatus(row)" />
                </template>
              </el-table-column>
              <el-table-column label="创建人" prop="CreatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="创建时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="修改人" prop="UpdatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="修改时间" prop="UpdatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="操作" width="100" align="center" fixed="right">
                <template #default="{ row }">
                  <!-- <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.delete`" type="danger" size="small" plain @click="onItemDelete(row.Id)">
                    删除
                  </el-button> -->
                  <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.edit`" type="primary" size="small" plain @click="onItemEdit(row.Id)">
                    编辑
                  </el-button>
                </template>
              </el-table-column>
            </el-table>
            <FaPagination :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
          </div>
        </div>
        <div v-else class="flex flex-col h-full w-full justify-center">
          <div class="text-[32px] text-[var(--el-text-color-placeholder)] text-center">
            请在左侧新增或选择一个字典
          </div>
        </div>
      </FaLayoutContainer>
    </div>

    <DialogItemEdit v-if="dialogItemEditOption.visible" v-model="dialogItemEditOption.visible" :data-id="dialogItemEditOption.dataId" :default-category-id="dialogItemEditOption.categoryId" @ok="getDataList()" />
    <DialogCategoryEdit v-if="dialogCategoryEditOption.visible" v-model="dialogCategoryEditOption.visible" :data-id="dialogCategoryEditOption.dataId" :default-p-id="dialogCategoryEditOption.parentId" @ok="getTreeList()" />
  </div>
</template>

<style scoped>
  :deep(.el-tree) {
    .el-tree-node__content {
      height: 60px;
    }
  }
</style>
