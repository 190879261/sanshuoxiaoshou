<script setup lang="ts">
import api from '@/api'
import { TreeEleProps } from '@/utils/const'
import dayjs from '@/utils/dayjs'
// import { getEnumOptions } from '@/utils/common'

defineOptions({
  name: 'ChooseMaterialInfoSingle',
})

const props = withDefaults(
  defineProps<{
    title?: string
    width?: string
    search?: any
    defaultCheckValue: number
  }>(),
  {
    title: '选择原料',
    width: '80%',
    search: {},
    // defaultCheckValue: 0,
  },
)

const emits = defineEmits<{
  pick: [data: any]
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
  api.get('api/MaterialCategory/get/tree', { params: { search: searchTreeTitle.value } }).then((res: any) => {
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

// ------------------------------------------------ 左侧树形目录 end ------------------------------------------------

const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

const visible = defineModel<boolean>({
  default: false,
})

// 列表
const dataList = ref([])

const pageQuery = ref<any>({
  Name: '',
})

// 列表勾选数据
const selectionData = ref({
  data: {},
  id: 0,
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
  api.post('api/MaterialInfo/get/pagelist', fianlSearchQuery).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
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

// 树节点点击
function onTreeNodeClick(data: any) {
  formData.value = data
  if (pageQuery.value.CategoryId === data.Id) {
    delete pageQuery.value.CategoryId
    treeRef.value.setCurrentKey(null)
  }
  else {
    pageQuery.value.CategoryId = data.Id
  }
  currentChange()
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

// ------------- 图片预览 ------------------

onMounted(() => {
  selectionData.value.id = props.defaultCheckValue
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
                <el-tree ref="treeRef" :data="treeListData" :props="TreeEleProps" node-key="Id" empty-text="暂无数据" :expand-on-click-node="false" @node-click="onTreeNodeClick">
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
                  <label>原料名称</label>
                  <el-input v-model="pageQuery.Name" clearable placeholder="请输入" @change="currentChange()" />
                </li>
                <li class="filter-item">
                  <label>规格型号</label>
                  <el-input v-model="pageQuery.Spec" clearable placeholder="请输入" @change="currentChange()" />
                </li>
                <li class="filter-item">
                  <label>品牌</label>
                  <el-input v-model="pageQuery.Brand" clearable placeholder="请输入" @change="currentChange()" />
                </li>
                <li class="filter-item">
                  <label>供应商</label>
                  <el-input v-model="pageQuery.SupplierName" clearable placeholder="请输入" @change="currentChange()" />
                </li>
              </ul>
            </div>

            <el-table v-loading="loading" class="my-4" :data="dataList" stripe highlight-current-row border height="calc(100vh - 485px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @current-change="tableCurrentChange">
              <el-table-column label="" width="35" align="center" fixed="left">
                <template #default="{ row }">
                  <el-radio v-model="selectionData.id" :label="row.Id" />
                </template>
              </el-table-column>
              <el-table-column label="原料名称" prop="Name" min-width="200" align="center" sortable="custom" show-overflow-tooltip fixed="left" />
              <el-table-column label="原料分类" prop="CategoryName" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="原料编号" prop="Code" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="规格型号" prop="Spec" min-width="120" align="center" show-overflow-tooltip />
              <el-table-column label="所属分类" prop="CategoryName" min-width="120" align="center" show-overflow-tooltip />
              <el-table-column label="单位" prop="Unit" min-width="120" align="center" />
              <el-table-column label="品牌" prop="Brand" min-width="140" align="center" show-overflow-tooltip />
              <el-table-column label="技术参数" prop="TechParam" min-width="180" align="center" show-overflow-tooltip />
              <el-table-column label="供应商" prop="SupplierName" min-width="180" align="center" show-overflow-tooltip />
              <el-table-column label="进货价" prop="PurchasePrice" width="140" header-align="center" align="right" sortable="custom" />
              <el-table-column label="批发价" prop="WholesalePrice" width="140" header-align="center" align="right" sortable="custom" />
              <el-table-column label="零售价" prop="RetailPrice" width="140" header-align="center" align="right" sortable="custom" />
              <el-table-column label="图片" width="140" align="center">
                <template #default="{ row }">
                  <div v-if="row.AttachList && row.AttachList.length > 0" class="image-stack-container" @click="handlePreview(row.AttachList)">
                    <!-- 第一张图片作为主图 -->
                    <ElImage :src="row.AttachList[0].url || row.AttachList[0].FileWebPath" class="main-image" fit="cover" lazy />
                    <!-- 叠加层显示图片数量 -->
                    <div v-if="row.AttachList.length > 1" class="image-count-overlay">
                      +{{ row.AttachList.length - 1 }}
                    </div>
                  </div>
                  <div v-else class="no-image-preview">
                    无图片
                  </div>
                </template>
              </el-table-column>
              <el-table-column label="状态" prop="Status" sortable="custom" width="100" align="center">
                <template #default="{ row }">
                  <el-switch v-model="row.Status" :disabled="true" />
                </template>
              </el-table-column>
              <el-table-column label="创建人" prop="CreatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="创建时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="修改人" prop="UpdatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
              <el-table-column label="修改时间" prop="UpdatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
            </el-table>
            <FaPagination :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
            <!-- 图片预览 -->
            <el-image-viewer v-if="imagesPreviewOptions.visible" :url-list="imagesPreviewOptions.srcList" :initial-index="imagesPreviewOptions.index" @close="imagesPreviewOptions.visible = false" />
          </div>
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

<style scoped>
.el-overlay-dialog {
  overflow: inherit;
}

.table-tool li {
  margin-bottom: 0 !important;
}
</style>
