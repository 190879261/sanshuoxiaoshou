<script setup lang="ts">
import api from '@/api'
import { TreeEleProps } from '@/utils/const'
import dayjs from '@/utils/dayjs'

defineOptions({
  name: 'ChooseProductInfoSingle',
})

const props = withDefaults(
  defineProps<{
    title?: string
    width?: string
    search?: any
    defaultCheckValue: number
  }>(),
  {
    title: '选择产品',
    width: '80%',
    search: {},
  },
)

const emits = defineEmits<{
  pick: [rows: any[]]
}>()

// ------------------------------------------------ 左侧树形目录 ------------------------------------------------

const loading = ref(false)
const treeRef = ref()
const searchTreeTitle = ref<string>('')
const treeListData = ref<any>()
const formData = ref<any>({ Id: 0 })

function getTreeList() {
  formData.value = {}
  loading.value = true
  api.get('api/ProductCategory/get/tree', { params: { search: searchTreeTitle.value } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      res.Data ??= []
      treeListData.value = res.Data
    }
  })
}

// ------------------------------------------------ 左侧树形目录 end ------------------------------------------------

// 分页状态
const pageIndex = ref(1)
const pageSize = ref(20)
const dataTotal = ref(0)

const visible = defineModel<boolean>({
  default: false,
})

const dataList = ref([])
const pageQuery = ref<any>({ Name: '' })

// 表格 ref + 勾选管理
const tableRef = ref()
const preservedSelectionIds = ref<Set<number>>(new Set())
let suppressSelectionUpdate = false

function handleSelectionChange(selection: any[]) {
  multipleSelection.value = selection
  if (suppressSelectionUpdate) return

  const currentPageIds = new Set((dataList.value as any[]).map((row: any) => row.Id))
  const nextIds = new Set(preservedSelectionIds.value)
  for (const id of currentPageIds) nextIds.delete(id)
  for (const row of selection) nextIds.add(row.Id)
  preservedSelectionIds.value = nextIds
}

const multipleSelection = ref<any[]>([])

function restoreSelection() {
  nextTick(() => {
    if (!tableRef.value) return
    suppressSelectionUpdate = true
    tableRef.value.clearSelection()
    const rowsToSelect = (dataList.value as any[]).filter(row => preservedSelectionIds.value.has(row.Id))
    rowsToSelect.forEach((row) => {
      tableRef.value.toggleRowSelection(row, true)
    })
    suppressSelectionUpdate = false
  })
}

function onSelectAll() {
  if (!tableRef.value || !dataList.value.length) return
  tableRef.value.toggleAllSelection()
}

function onClearSelection() {
  suppressSelectionUpdate = true
  tableRef.value?.clearSelection()
  suppressSelectionUpdate = false
  preservedSelectionIds.value = new Set()
}

/**
 * 获取数据列表
 */
function getDataList() {
  loading.value = true
  const fianlSearchQuery = {
    PageInfo: { PageIndex: pageIndex.value, PageSize: pageSize.value, OrderBy: 'Id DESC' },
    ...pageQuery.value,
    ...props.search,
  }
  api.post('api/ProductInfo/get/pagelist', fianlSearchQuery).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
      restoreSelection()
    }
  })
}

function handleCurrentChange(page: number) {
  pageIndex.value = page
  getDataList()
}

function handleSizeChange(size: number) {
  pageSize.value = size
  pageIndex.value = 1
  getDataList()
}

const orderByColumnMap = new Map<string, string>()
orderByColumnMap.set('FlagText', 'Flag')

function handleSortChange(data: { prop: string | null, order: string | null }) {
  const { prop, order } = data
  if (!prop || !order) return
  const columnTir = orderByColumnMap.get(prop as string) ?? prop
  const dir = order === 'ascending' ? 'ASC' : 'DESC'
  pageIndex.value = 1
  const fianlSearchQuery = {
    PageInfo: { PageIndex: pageIndex.value, PageSize: pageSize.value, OrderBy: `${columnTir} ${dir}` },
    ...pageQuery.value,
    ...props.search,
  }
  loading.value = true
  api.post('api/ProductInfo/get/pagelist', fianlSearchQuery).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
      restoreSelection()
    }
  })
}

function onPick() {
  if (preservedSelectionIds.value.size > 0) {
    const allSelectedRows: any[] = []
    ;(dataList.value as any[]).forEach(row => {
      if (preservedSelectionIds.value.has(row.Id)) allSelectedRows.push(row)
    })
    emits('pick', allSelectedRows)
  }
  onCancel()
}

function onCancel() {
  visible.value = false
}

function onTreeNodeClick(data: any) {
  formData.value = data
  if (pageQuery.value.CategoryId === data.Id) {
    delete pageQuery.value.CategoryId
    treeRef.value.setCurrentKey(null)
  }
  else {
    pageQuery.value.CategoryId = data.Id
  }
  pageIndex.value = 1
  getDataList()
}

// ------------- 图片预览 ------------------

const imagesPreviewOptions = ref({
  visible: false,
  srcList: [] as any,
  index: 0,
})

function handlePreview(files: any[]) {
  imagesPreviewOptions.value.srcList = files.map(f => f.url || f.FileWebPath)
  imagesPreviewOptions.value.index = 0
  imagesPreviewOptions.value.visible = true
}

watch(visible, (val) => {
  if (val) {
    preservedSelectionIds.value = new Set()
    multipleSelection.value = []
    pageIndex.value = 1
    getDataList()
  }
})

onMounted(() => {
  getTreeList()
  getDataList()
})
</script>

<template>
  <div>
    <el-dialog v-model="visible" :title="title" :width="width" :close-on-click-modal="false" append-to-body destroy-on-close draggable @close="onCancel">
      <template #default>
        <div class="dialog-border flex gap-2" style="height: calc(100vh - 330px); padding: 10px 0;">
          <div style="width: 20%; padding: 0 10px;border: 1px solid #eee;border-radius: 5px;">
            <ElInput v-model="searchTreeTitle" placeholder="请输入关键词筛选" clearable class="mx-[0] my-[10px]" @change="getTreeList()" />
            <ElScrollbar height="510">
              <div class="myTree-new">
                <el-tree ref="treeRef" :data="treeListData" :props="TreeEleProps" node-key="Id" empty-text="暂无数据" :expand-on-click-node="false" default-expand-all @node-click="onTreeNodeClick">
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
          </div>

          <div style="width: 80%;padding: 10px; overflow-x: scroll; border: 1px solid #eee;border-radius: 5px;">
            <div class="table-tool" style="margin-bottom: 0;">
              <ul class="filter-container">
                <li class="filter-item">
                  <label>产品名称</label>
                  <el-input v-model="pageQuery.Name" clearable placeholder="请输入" @change="handleCurrentChange(1)" />
                </li>
                <li class="filter-item">
                  <label>规格型号</label>
                  <el-input v-model="pageQuery.Spec" clearable placeholder="请输入" @change="handleCurrentChange(1)" />
                </li>
                <li class="filter-item">
                  <el-button type="primary" plain size="small" @click="onSelectAll">
                    全选当前页
                  </el-button>
                </li>
                <li class="filter-item">
                  <el-button type="danger" plain size="small" @click="onClearSelection">
                    清空全部
                  </el-button>
                </li>
                <li class="filter-item" style="margin-left: auto;">
                  <span style="color: #409EFF; font-size: 14px;">
                    已选 {{ preservedSelectionIds.size }} 项
                  </span>
                </li>
              </ul>
            </div>

            <el-table ref="tableRef" v-loading="loading" row-key="Id" class="my-4" :data="dataList" stripe border height="calc(100vh - 485px)" @sort-change="handleSortChange" @selection-change="handleSelectionChange">
              <el-table-column type="selection" width="40" align="center" fixed="left" />
              <el-table-column label="产品名称" prop="Name" min-width="200" align="center" sortable="custom" show-overflow-tooltip fixed />
              <el-table-column label="规格型号" prop="Spec" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="类别" prop="CategoryName" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="金额" prop="TotalPrice" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="状态" prop="Status" sortable="custom" width="100" align="center">
                <template #default="{ row }">
                  <el-switch v-model="row.Status" :disabled="true" />
                </template>
              </el-table-column>
              <el-table-column label="备注" prop="Remark" min-width="150" align="left" show-overflow-tooltip />
              <el-table-column label="图片" width="140" align="center">
                <template #default="{ row }">
                  <div v-if="row.AttachList && row.AttachList.length > 0" class="image-stack-container" @click="handlePreview(row.AttachList)">
                    <ElImage :src="row.AttachList[0].url || row.AttachList[0].FileWebPath" class="main-image" fit="cover" lazy />
                    <div v-if="row.AttachList.length > 1" class="image-count-overlay">
                      +{{ row.AttachList.length - 1 }}
                    </div>
                  </div>
                  <div v-else class="no-image-preview">
                    无图片
                  </div>
                </template>
              </el-table-column>
              <el-table-column label="创建人" prop="CreatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="创建时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="修改人" prop="UpdatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="修改时间" prop="UpdatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
            </el-table>

            <el-pagination
              class="mt-[16px] justify-end"
              v-model:current-page="pageIndex"
              v-model:page-size="pageSize"
              :page-sizes="[10, 20, 30, 40, 50, 100]"
              :total="dataTotal"
              layout="total, sizes, prev, pager, next, jumper"
              background
              @current-change="handleCurrentChange"
              @size-change="handleSizeChange"
            />

            <el-image-viewer v-if="imagesPreviewOptions.visible" :url-list="imagesPreviewOptions.srcList" :initial-index="imagesPreviewOptions.index" @close="imagesPreviewOptions.visible = false" />
          </div>
        </div>
      </template>
      <template #footer>
        <ElButton size="large" @click="onCancel">
          取消
        </ElButton>
        <ElButton v-if="preservedSelectionIds.size > 0" type="primary" size="large" @click="onPick">
          确定（已选 {{ preservedSelectionIds.size }} 项）
        </ElButton>
        <ElButton v-else type="primary" size="large" disabled>
          确定
        </ElButton>
      </template>
    </el-dialog>
  </div>
</template>

<style scoped>
.el-overlay-dialog {
  overflow: inherit;
}

.table-tool li {
  margin-bottom: 0 !important;
}
</style>