<script setup lang="ts">
import dayjs from 'dayjs'
// import dayjs from '@/utils/dayjs'
import api, { downloadFile } from '@/api'
import router from '@/router'
import { DatePickShortcuts, TreeEleProps } from '@/utils/const'
import DialogContentEdit from './components/DialogContentEdit/index.vue'
import DialogTreeEdit from './components/DialogTreeEdit/index.vue'

defineOptions({
  name: 'ProductIndex',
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
  api.get('api/ProductCategory/get/tree', { params: { search: searchTreeTitle.value } }).then((res: any) => {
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
      api.delete('api/ProductCategory/Delete', { params: { id: row.Id } }).then((res: any) => {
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
const searchRangeDate = ref([])

// 批量选择的
const selectionDataList = ref([])
// 列表
const dataList = ref([])

const pageQuery = ref<any>({
  Name: '',
})

/**
 * 获取数据列表
 */
function getDataList() {
  api.post('api/ProductInfo/get/pagelist', {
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
  api.get('api/ProductInfo/switch/status', { params: { id: row.Id } }).then((res: any) => {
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
  useFaModal().confirm({
    title: '确认信息',
    content: '确定要删除吗？',
    onConfirm: () => {
      api.delete('api/ProductInfo/Delete', { params: { ids: ids.join(',') } }).then((res: any) => {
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

// 导出
function onExport(command: string, row: any) {
  const { close } = useFaLoading({
    type: 'wave',
    text: '文件生成中...',
  })
  const url = `/api/ProductInfo/export?format=${command}&id=${row.Id}`
  api.get(url).then(async (res: any) => {
    if (res.Succeeded) {
      useFaToast().success('生成成功！')
      const ext = String(res.Data).toLowerCase().endsWith('.pdf') ? 'pdf' : 'xlsx'
      const fileName = `${row.Name || '产品信息'}.${ext}`
      await downloadFile(res.Data, fileName)
    }
    else {
      useFaToast().error(res.Data)
    }
  }).finally(() => {
    close()
  })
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
              <el-tree ref="treeRef" :data="treeListData" :props="TreeEleProps" node-key="Id" empty-text="暂无数据" :expand-on-click-node="false" default-expand-all @node-click="onTreeNodeClick">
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
                <label>编号</label>
                <el-input v-model="pageQuery.Code" clearable placeholder="请输入" @change="currentChange()" />
              </li> -->
              <li class="filter-item">
                <label>产品名称</label>
                <el-input v-model="pageQuery.Name" clearable placeholder="请输入" @change="currentChange()" />
              </li>
              <li class="filter-item">
                <label>规格型号</label>
                <el-input v-model="pageQuery.Spec" clearable placeholder="请输入" @change="currentChange()" />
              </li>
              <li class="filter-item">
                <label>创建时间</label>
                <el-date-picker v-model="searchRangeDate" type="daterange" range-separator="至" start-placeholder="开始日期" end-placeholder="结束日期" value-format="YYYY-MM-DD" :shortcuts="DatePickShortcuts" @change="searchDateChange" />
              </li>
              <li class="filter-item">
                <label>打印机</label>
                <ClodopPrinterSelect class="w-[200px]" />
              </li>
            </ul>
          </div>

          <el-table v-loading="loading" :data="dataList" stripe highlight-current-row border height="calc(100vh - 270px)" @sort-change="(sc) => sortChange(sc, orderByColumnMap)" @selection-change="selectionDataList = $event">
            <el-table-column type="selection" align="center" :selectable="dataItemSelectable" fixed />
            <el-table-column label="产品名称" prop="Name" min-width="200" align="center" sortable="custom" show-overflow-tooltip fixed />
            <el-table-column label="规格型号" prop="Spec" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="类别" prop="CategoryName" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="金额" prop="TotalPrice" min-width="140" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="状态" prop="Status" sortable="custom" width="100" align="center">
              <template #default="{ row }">
                <el-switch v-model="row.Status" :disabled="!(auth([`${router.currentRoute.value.meta.authPrefix}.edit`]))" @change="onSwitchStatus(row)" />
              </template>
            </el-table-column>
            <el-table-column label="备注" prop="Remark" min-width="150" align="left" show-overflow-tooltip />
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
            <el-table-column label="创建人" prop="CreatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="创建时间" prop="CreatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="修改人" prop="UpdatedUserName" width="120" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="修改时间" prop="UpdatedTime" :formatter="(_row, _column, cellValue, _index) => { return dayjs(cellValue).format('YYYY-MM-DD HH:mm') }" width="160" align="center" sortable="custom" show-overflow-tooltip />
            <el-table-column label="操作" width="340" align="center" fixed="right">
              <template #default="{ row }">
                <div class="inline-flex items-center justify-center gap-3">
                  <el-dropdown v-auth="`${router.currentRoute.value.meta.authPrefix}.export`" size="large" trigger="click" @command="onExport($event, row)">
                    <el-button type="primary" size="small">
                      导出
                    </el-button>
                    <template #dropdown>
                      <el-dropdown-menu>
                        <el-dropdown-item command="excel">
                          导出为Excel文件
                        </el-dropdown-item>
                        <el-dropdown-item command="pdf">
                          导出为PDF文件
                        </el-dropdown-item>
                      </el-dropdown-menu>
                    </template>
                  </el-dropdown>
                  <ClodopPrint
                    v-auth="`${router.currentRoute.value.meta.authPrefix}.export`"
                    :api-url="`/api/ProductInfo/export?format=pdf&id=${row.Id}`"
                    method="get"
                    title="产品信息"
                    size="small"
                  />
                  <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.edit`" type="primary" size="small" plain @click="onItemEdit(row.Id)">
                    编辑
                  </el-button>
                </div>
              </template>
            </el-table-column>
          </el-table>
          <FaPagination class="mt-4" :page="pageInfo.PageIndex" :size="pageInfo.PageSize" :total="dataTotal" @page-change="currentChange" @size-change="sizeChange" />
        </div>
      </FaLayoutContainer>
    </div>

    <DialogContentEdit v-if="dialogContentEditOption.visible" v-model="dialogContentEditOption.visible" :data-id="dialogContentEditOption.dataId" :default-category-id="dialogContentEditOption.categoryId" @ok="getDataList()" />
    <DialogTreeEdit v-if="dialogTreeEditOption.visible" v-model="dialogTreeEditOption.visible" :data-id="dialogTreeEditOption.dataId" :default-p-id="dialogTreeEditOption.parentId" @ok="getTreeList()" />
    <el-image-viewer v-if="imagesPreviewOptions.visible" :url-list="imagesPreviewOptions.srcList" :initial-index="imagesPreviewOptions.index" @close="imagesPreviewOptions.visible = false" />
  </div>
</template>