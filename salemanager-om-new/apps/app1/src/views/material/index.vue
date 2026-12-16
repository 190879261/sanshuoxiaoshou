<script setup lang="ts">
import dayjs from 'dayjs'
// import dayjs from '@/utils/dayjs'
import api from '@/api'
import router from '@/router'
// import { getEnumOptions } from '@/utils/common'
import { TreeEleProps } from '@/utils/const' // DatePickShortcuts
import DialogContentEdit from './components/DialogContentEdit/index.vue'
import DialogTreeEdit from './components/DialogTreeEdit/index.vue'

defineOptions({
  name: 'MaterialIndex',
})

const { auth } = useAppAuth()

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

// 删除
function onCategoryDelete(row: any) {
  useFaModal().confirm({
    title: '确认信息',
    content: `确定删除【${row.Name}】吗？同时会删除该数据下的所有子数据`,
    onConfirm: () => {
      api.delete('api/MaterialCategory/Delete', { params: { id: row.Id } }).then((res: any) => {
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

const dialogTreeEditOption = ref({
  visible: false,
  parentId: 0,
  dataId: 0,
})

function onCategoryEdit(id: number, pid: number) {
  dialogTreeEditOption.value.parentId = pid
  dialogTreeEditOption.value.dataId = id
  dialogTreeEditOption.value.visible = true
}

// --------编辑Dialog 结束----------

// ------------------------------------------------ 左侧树形目录 end ------------------------------------------------

// ------------------------------------------------ 右侧列表 ------------------------------------------------

const { pageInfo, dataTotal, sizeChange, currentChange, sortChange } = useMyPagination(getDataList)

// 搜索时间
// const searchRangeDate = ref([])

// 批量选择的
const selectionDataList = ref([])
// 列表
const dataList = ref([])

const pageQuery = ref<any>({
  Name: '',
})

// const myOptions = ref({
//   flagOptions: [] as any,
// })

/**
 * 获取数据列表
 */
function getDataList() {
  api.post('api/MaterialInfo/get/pagelist', {
    PageInfo: pageInfo.value,
    ...pageQuery.value,
  }).then((res: any) => {
    if (res.Succeeded) {
      dataList.value = res.Data.Items
      dataTotal.value = res.Data.TotalCount

      // myOptions.value.flagOptions = getEnumOptions(res.Extras.Enums, 'Flag')
    }
  })
}

// 切换状态
function onSwitchStatus(row: any) {
  const sourceData = !row.Status
  api.get('api/MaterialInfo/switch/status', { params: { id: row.Id } }).then((res: any) => {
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

  // 先校验这些原料在库存中是否还有数量
  api.get('api/MaterialInfo/get/stock-check', { params: { ids: ids.join(',') } }).then((res: any) => {
    if (!res.Succeeded) {
      useFaToast().error(res.Data)
      return
    }
    const stockList: any[] = res.Data ?? []
    if (stockList.length === 0) {
      // 没有库存，直接软删除原料
      useFaModal().confirm({
        title: '确认信息',
        content: '确定要删除吗？',
        onConfirm: () => doItemDelete(ids, 'soft'),
        onCancel: () => {},
      })
      return
    }

    // 有库存，弹出三选项确认框
    const detailText = stockList
      .map((item: any) => `「${item.Name}」库存内还有 ${Number(item.Quantity).toFixed(2)}${item.Unit || ''}`)
      .join('；')
    deleteConfirmOption.value.ids = ids
    deleteConfirmOption.value.content = `${detailText}，请确认删除原料`
    deleteConfirmOption.value.visible = true
  }).catch(() => {
    useFaToast().error('库存校验失败，请稍后重试')
  })
}

const deleteConfirmOption = ref({
  visible: false,
  ids: [] as number[],
  content: '',
})

function doItemDelete(ids: number[], mode: 'clear' | 'soft') {
  api.delete('api/MaterialInfo/Delete', { params: { ids: ids.join(','), mode } }).then((res: any) => {
    deleteConfirmOption.value.visible = false
    if (res.Succeeded) {
      useFaToast().success(res.Data)
      currentChange()
    }
    else {
      useFaToast().error(res.Data)
    }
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

// --------编辑Dialog----------

const dialogContentEditOption = ref({
  visible: false,
  categoryId: 0,
  dataId: 0,
})

function onItemEdit(id: number) {
  dialogContentEditOption.value.categoryId = formData.value.Id
  dialogContentEditOption.value.dataId = id
  dialogContentEditOption.value.visible = true
}

// --------编辑Dialog 结束----------

// ------------------------------------------------ 右侧列表 end ------------------------------------------------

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

// 刷新树数据
function onTreeRefresh() {
  delete pageQuery.value.CategoryId
  getTreeList()
  currentChange()
}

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
          <ElButtonGroup v-auth="`${router.currentRoute.value.meta.authPrefix}.tree-add`" class="inline-flex w-full">
            <ElButton type="primary" class="w-full" @click="onCategoryEdit(0, 0)">
              新增分类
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
              <!-- default-expand-all -->
              <el-tree ref="treeRef" :data="treeListData" :props="TreeEleProps" node-key="Id" empty-text="暂无数据" :expand-on-click-node="false" accordion @node-click="onTreeNodeClick">
                <template #default="{ node, data }">
                  <div class="custom-tree-node">
                    <div class="label" :title="node.label">
                      {{ node.label }}
                    </div>
                    <!-- <div class="code">
                      {{ data.Code }}
                    </div> -->
                    <div class="actions">
                      <ElButtonGroup>
                        <ElButton v-auth="`${router.currentRoute.value.meta.authPrefix}.tree-add`" type="primary" plain size="small" @click="onCategoryEdit(0, data.Id)">
                          <template #icon>
                            <FaIcon name="i-ep:plus" />
                          </template>
                        </ElButton>
                        <ElButton v-auth="`${router.currentRoute.value.meta.authPrefix}.tree-edit`" type="info" plain size="small" @click="onCategoryEdit(data.Id, data.parentId)">
                          <template #icon>
                            <FaIcon name="i-ep:edit" />
                          </template>
                        </ElButton>
                        <ElButton v-auth="`${router.currentRoute.value.meta.authPrefix}.tree-delete`" type="danger" plain size="small" @click="onCategoryDelete(data)">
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

        <div>
          <div class="table-tool mb-0">
            <ul class="filter-container">
              <li class="filter-item">
                <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.add`" type="primary" @click="onItemEdit(0)">
                  <template #icon>
                    <FaIcon name="i-ep:plus" />
                  </template>
                  添加
                </el-button>
              </li>
              <li class="filter-item">
                <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.delete`" type="danger" @click="onItemDelete()">
                  <template #icon>
                    <FaIcon name="i-ep:delete" />
                  </template>
                  删除
                </el-button>
              </li>
              <!-- <li class="filter-item">
                <label>原料编号</label>
                <el-input v-model="pageQuery.Code" clearable placeholder="请输入" @change="currentChange()" />
              </li> -->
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
              <!-- <li class="filter-item">
                <label>创建时间</label>
                <el-date-picker v-model="searchRangeDate" type="daterange" range-separator="至" start-placeholder="开始日期" end-placeholder="结束日期" value-format="YYYY-MM-DD" :shortcuts="DatePickShortcuts" @change="searchDateChange" />
              </li> -->
            </ul>
          </div>

          <el-table v-loading="loading" :data="dataList" stripe highlight-current-row border height="calc(100vh - 270px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataList = $event">
            <el-table-column type="selection" align="center" :selectable="dataItemSelectable" fixed />
            <el-table-column label="原料名称" prop="Name" min-width="200" align="center" sortable="custom" show-overflow-tooltip fixed />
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
                <el-switch v-model="row.Status" :disabled="!(auth([`${router.currentRoute.value.meta.authPrefix}.edit`]))" @change="onSwitchStatus(row)" />
              </template>
            </el-table-column>
            <el-table-column label="创建人" prop="CreatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="创建时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="修改人" prop="UpdatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="修改时间" prop="UpdatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="操作" width="160" align="center" fixed="right">
              <template #default="{ row }">
                <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.delete`" type="danger" size="small" plain @click="onItemDelete(row.Id)">
                  删除
                </el-button>
                <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.edit`" type="primary" size="small" plain @click="onItemEdit(row.Id)">
                  编辑
                </el-button>
              </template>
            </el-table-column>
          </el-table>
          <FaPagination class="mt-4" :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
        </div>
      </FaLayoutContainer>
    </div>
    <!-- 图片预览 -->
    <el-image-viewer v-if="imagesPreviewOptions.visible" :url-list="imagesPreviewOptions.srcList" :initial-index="imagesPreviewOptions.index" @close="imagesPreviewOptions.visible = false" />
    <DialogContentEdit v-if="dialogContentEditOption.visible" v-model="dialogContentEditOption.visible" :data-id="dialogContentEditOption.dataId" :default-category-id="dialogContentEditOption.categoryId" @ok="getDataList()" />
    <DialogTreeEdit v-if="dialogTreeEditOption.visible" v-model="dialogTreeEditOption.visible" :data-id="dialogTreeEditOption.dataId" :default-p-id="dialogTreeEditOption.parentId" @ok="getTreeList()" />

    <el-dialog v-model="deleteConfirmOption.visible" title="删除原料确认" width="480px" :close-on-click-modal="false" append-to-body>
      <div class="text-[15px] leading-7">
        {{ deleteConfirmOption.content }}
      </div>
      <template #footer>
        <el-tooltip content="删除原料以及库存，库存记录等会直接清零并消失" placement="top">
          <el-button type="danger" @click="doItemDelete(deleteConfirmOption.ids, 'clear')">
            确认
          </el-button>
        </el-tooltip>
        <el-tooltip content="只删除原料，不删除库存" placement="top">
          <el-button type="warning" @click="doItemDelete(deleteConfirmOption.ids, 'soft')">
            软删除
          </el-button>
        </el-tooltip>
        <el-tooltip content="不删除任何" placement="top">
          <el-button @click="deleteConfirmOption.visible = false">
            取消
          </el-button>
        </el-tooltip>
      </template>
    </el-dialog>
  </div>
</template>