<script setup lang="ts">
// import { getEnumOptions } from '@/utils/common'
// import dayjs from '@/utils/dayjs'
import api from '@/api'
import router from '@/router'
import { TreeEleProps } from '@/utils/const'
import DialogEdit from './components/DialogEdit/index.vue'

defineOptions({
  name: 'TreeIndex',
})

const loading = ref(false)
const searchTreeTitle = ref<string>('')
const treeListData = ref<any>()
const formData = ref<any>({ Id: 0 })
onMounted(() => {
  getTreeList()
})

function getTreeList() {
  loading.value = true
  api.get('api/Tree/get/tree', { params: { search: searchTreeTitle.value } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      res.Data ??= []
      treeListData.value = res.Data
      if (res.Data.length > 0) {
        formData.value = res.Data[0]
      }
    }
  })
}

function onSearchCategory() {
  formData.value = {}
  getTreeList()
}

function onTreeNodeClick(data: any) {
  formData.value = data
}

// 删除
function onDelete() {
  useFaModal().confirm({
    title: '确认信息',
    content: `确定删除【${formData.value.Name}】吗？同时会删除该数据下的所有子数据`,
    onConfirm: () => {
      api.delete('api/Tree/Delete', { params: { id: formData.value.Id } }).then((res: any) => {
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

const dialogEditOption = ref({
  visible: false,
  dataId: 1,
})

function onDialogEditOK() {
  getTreeList()
}

function onEdit(id: number) {
  dialogEditOption.value.dataId = id
  dialogEditOption.value.visible = true
}

// --------编辑Dialog 结束----------
</script>

<template>
  <div>
    <el-row :gutter="20">
      <el-col :span="5">
        <FaPageMain title="材料类别" class="mr-0">
          <div class="tree-search-box">
            <el-input v-model="searchTreeTitle" clearable placeholder="请输入关键词筛选" @change="onSearchCategory" />
          </div>
          <div class="myTree">
            <el-tree :data="treeListData" :highlight-current="true" :expand-on-click-node="true" :default-expand-all="true" :props="TreeEleProps" empty-text="暂无数据" @node-click="onTreeNodeClick" />
          </div>
        </FaPageMain>
      </el-col>
      <el-col :span="19" class="pl-0">
        <FaPageMain title="详情" class="ml-0">
          <div class="table-tool">
            <div class="btn-container">
              <el-button v-auth="`${router.currentRoute.value.meta.authPrefix}.add`" type="primary" @click="onEdit(0)">
                <template #icon>
                  <FaIcon name="i-ep:plus" />
                </template>
                添加
              </el-button>
              <el-button v-if="formData.Id" v-auth="`${router.currentRoute.value.meta.authPrefix}.edit`" type="primary" @click="onEdit(formData.Id)">
                <template #icon>
                  <FaIcon name="i-ep:edit" />
                </template>
                编辑
              </el-button>
              <el-button v-if="formData.Id" v-auth="`${router.currentRoute.value.meta.authPrefix}.delete`" type="danger" @click="onDelete">
                <template #icon>
                  <FaIcon name="i-ep:delete" />
                </template>
                删除
              </el-button>
            </div>
          </div>
          <div v-if="formData.Id">
            <el-descriptions title="" :column="2" border>
              <el-descriptions-item label="标识">
                {{ formData.Code }}
              </el-descriptions-item>
              <el-descriptions-item label="名称">
                {{ formData.Name }}
              </el-descriptions-item>

              <el-descriptions-item label="备注">
                {{ formData.Remark }}
              </el-descriptions-item>
              <el-descriptions-item label="上级名称">
                {{ formData.ParentName }}
              </el-descriptions-item>

              <el-descriptions-item label="排序数字">
                {{ formData.OrderNo }}
              </el-descriptions-item>
              <el-descriptions-item label="状态">
                {{ formData.Status ? "启用" : "禁用" }}
              </el-descriptions-item>

              <el-descriptions-item label="完整路径">
                {{ formData.FullName }}
              </el-descriptions-item>
              <el-descriptions-item label="完整排序">
                {{ formData.FullOrderNo }}
              </el-descriptions-item>

              <!-- <el-descriptions-item label="编号">{{ formData.Id }}</el-descriptions-item> -->

              <el-descriptions-item label="创建时间">
                {{ formData.CreatedTime }}
              </el-descriptions-item>
              <el-descriptions-item label="最后更新时间">
                {{ formData.UpdatedTime }}
              </el-descriptions-item>
            </el-descriptions>
          </div>
          <span v-else class="text-[#606266] mt-[150px] text-center block">点击左侧树以查看详情</span>
        </FaPageMain>
      </el-col>
    </el-row>

    <DialogEdit v-if="dialogEditOption.visible" v-model="dialogEditOption.visible" v-model:data-id="dialogEditOption.dataId" @ok="onDialogEditOK" />
  </div>
</template>
