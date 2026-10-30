<script setup lang="ts">
import type { TreeInstance } from 'element-plus'
import api from '@/api'
import { TreeEleProps } from '@/utils/const'

const props = withDefaults(
  defineProps<{
    width?: string
    title?: string
    defaultCheckId: number
  }>(),
  {
    width: '25%',
    title: '选择分类',
    // defaultCheckId: 0,
  },
)
const emits = defineEmits<{
  pick: [data: any]
}>()

const searchTreeTitle = ref<string>('')
const treeListData = ref<any>()
const treeRef = useTemplateRef<TreeInstance>('myTree')

const visible = defineModel<boolean>({
  default: false,
})

const loading = ref(false)

const checkData = ref<any>({
  Id: 0,
  Name: '',
})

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
      if (props.defaultCheckId > 0) {
        // 默认选中
        const tree = unref(treeRef)
        if (tree) {
          tree.setCheckedKeys([props.defaultCheckId], true)
        }
      }
    }
  })
}

function onSubmit() {
  emits('pick', checkData.value)
  onCancel()
}

function treeCheckChange(val: any, checked: boolean) {
  if (checked) {
    const tree = unref(treeRef)
    if (tree) {
      tree.setCheckedKeys([val.Id], true)
    }
    // proxy.$refs.tree.setCheckedKeys([val.Id], true)
    checkData.value.Id = val.Id
    checkData.value.Name = val.Name
  }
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
          <div class="h-[400px]">
            <el-scrollbar class="h-full">
              <el-input v-model="searchTreeTitle" clearable placeholder="请输入关键词筛选" @change="getTreeList()" />
              <div class="myTree">
                <el-tree ref="myTree" :data="treeListData" node-key="Id" :check-strictly="true" show-checkbox :default-expand-all="true" :props="TreeEleProps" class="mt-[10px]" @check-change="treeCheckChange" />
              </div>
            </el-scrollbar>
          </div>
        </div>
      </template>
      <template #footer>
        <ElButton size="large" @click="onCancel">
          取消
        </ElButton>
        <ElButton type="primary" size="large" @click="onSubmit">
          确定
        </ElButton>
      </template>
    </el-dialog>
  </div>
</template>
