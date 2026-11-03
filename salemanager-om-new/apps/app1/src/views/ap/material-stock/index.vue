<script setup lang="ts">
import api from '@/api'
import { TreeEleProps } from '@/utils/const'
import DialogDetail from './components/DialogDetail/index.vue'

defineOptions({
  name: 'MaterialStockIndex',
})

// ------------------------------------------------ 左侧树形目录 ------------------------------------------------

const loading = ref(false)
const treeRef = ref()
const searchTreeTitle = ref<string>('')
const treeListData = ref<any>()

function getTreeList() {
  api.get('api/MaterialCategory/get/tree', { params: { search: searchTreeTitle.value } }).then((res: any) => {
    if (res.Succeeded) {
      res.Data ??= []
      treeListData.value = res.Data
    }
  })
}

// ------------------------------------------------ 右侧列表 ------------------------------------------------

const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

const dataList = ref([])

const pageQuery = ref<any>({
  Name: '',
  Code: '',
  Spec: '',
  Brand: '',
  CategoryId: 0,
})

/**
 * 获取数据列表
 */
function getDataList() {
  loading.value = true
  api.post('api/MaterialStock/get/pagelist', {
    PageInfo: pageInfo.value,
    ...pageQuery.value,
  }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount
    }
  }).catch(() => {
    loading.value = false
  })
}

const orderByColumnMap = new Map<string, string>()
orderByColumnMap.set('CTypeName', 'CType')

// 树节点点击
function onTreeNodeClick(data: any) {
  if (pageQuery.value.CategoryId === data.Id) {
    pageQuery.value.CategoryId = 0
    treeRef.value.setCurrentKey(null)
  }
  else {
    pageQuery.value.CategoryId = data.Id
  }
  currentChange()
}

// 刷新树数据
function onTreeRefresh() {
  pageQuery.value.CategoryId = 0
  treeRef.value.setCurrentKey(null)
  getTreeList()
  currentChange()
}

// --------详情Dialog----------

const dialogDetailOption = ref({
  visible: false,
  dataId: 0,
})

function onItemDetail(id: number) {
  dialogDetailOption.value.dataId = id
  dialogDetailOption.value.visible = true
}

// --------详情Dialog 结束----------

onMounted(() => {
  getTreeList()
  getDataList()
})
</script>

<template>
  <div class="flex flex-col h-full w-full absolute">
    <div>
      <FaLayoutContainer>
        <template #leftSide>
          <ElButtonGroup class="inline-flex w-full">
            <ElButton type="primary" class="w-full" disabled>
              原料分类
            </ElButton>
            <ElButton @click="onTreeRefresh">
              <template #icon>
                <FaIcon name="i-ep:refresh" />
              </template>
            </ElButton>
          </ElButtonGroup>
          <ElInput v-model="searchTreeTitle" placeholder="请输入关键词筛选" clearable class="mx-[0] my-[15px]" @change="getTreeList()" />
          <ElScrollbar>
            <div class="myTree-new">
              <el-tree ref="treeRef" :data="treeListData" :props="TreeEleProps" node-key="Id" empty-text="暂无数据" :expand-on-click-node="false" accordion @node-click="onTreeNodeClick">
                <template #default="{ node, data }">
                  <div class="custom-tree-node">
                    <div class="label" :title="node.label">
                      {{ node.label }}
                    </div>
                  </div>
                </template>
              </el-tree>
            </div>
          </ElScrollbar>
        </template>

        <div>
          <div class="table-tool mb-0">
            <ul class="filter-container">
              <li class="filter-item">
                <label>原料名称</label>
                <el-input v-model="pageQuery.Name" clearable placeholder="请输入" @change="currentChange()" />
              </li>
              <li class="filter-item">
                <label>原料编号</label>
                <el-input v-model="pageQuery.Code" clearable placeholder="请输入" @change="currentChange()" />
              </li>
              <li class="filter-item">
                <label>规格型号</label>
                <el-input v-model="pageQuery.Spec" clearable placeholder="请输入" @change="currentChange()" />
              </li>
              <li class="filter-item">
                <label>品牌</label>
                <el-input v-model="pageQuery.Brand" clearable placeholder="请输入" @change="currentChange()" />
              </li>
            </ul>
          </div>

          <el-table v-loading="loading" :data="dataList" stripe highlight-current-row border height="calc(100vh - 270px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)">
            <el-table-column label="原料名称" prop="Name" min-width="200" align="center" sortable="custom" show-overflow-tooltip fixed />
            <el-table-column label="原料编号" prop="Code" min-width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="规格型号" prop="Spec" min-width="140" align="center" show-overflow-tooltip />
            <el-table-column label="原料分类" prop="CategoryName" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="数量" prop="Quantity" width="110" header-align="center" align="right" sortable="custom">
              <template #default="{ row }">
                {{ row.Quantity?.toFixed(2) ?? '0.00' }}
              </template>
            </el-table-column>
            <el-table-column label="单位" prop="Unit" width="100" align="center" />
            <el-table-column label="品牌" prop="Brand" min-width="110" align="center" show-overflow-tooltip />
            <el-table-column label="进货价" prop="PurchasePrice" width="110" header-align="center" align="right" sortable="custom">
              <template #default="{ row }">
                ¥{{ row.PurchasePrice?.toFixed(2) }}
              </template>
            </el-table-column>
            <el-table-column label="金额" width="120" header-align="center" align="right" sortable="custom">
              <template #default="{ row }">
                ¥{{ ((row.Quantity ?? 0) * (row.PurchasePrice ?? 0)).toFixed(2) }}
              </template>
            </el-table-column>
            <el-table-column label="状态" prop="Status" width="100" align="center" sortable="custom">
              <template #default="{ row }">
                <el-tag :type="row.Status ? 'success' : 'info'">
                  {{ row.Status ? '启用' : '禁用' }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column label="备注" prop="Remark" min-width="160" align="left" show-overflow-tooltip />
            <el-table-column label="操作" width="100" align="center" fixed="right">
              <template #default="{ row }">
                <el-button type="primary" size="small" plain @click="onItemDetail(row.Id)">
                  详情
                </el-button>
              </template>
            </el-table-column>
          </el-table>
          <FaPagination class="mt-4" :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
        </div>
      </FaLayoutContainer>
    </div>

    <DialogDetail v-if="dialogDetailOption.visible" v-model="dialogDetailOption.visible" :data-id="dialogDetailOption.dataId" />
  </div>
</template>