<script setup lang="ts">
import api from '@/api'
import dayjs from '@/utils/dayjs'
import eventBus from '@/utils/eventBus'
// import { ElMessage, ElMessageBox } from 'element-plus'

defineOptions({
  name: 'ContractShow',
})
const route = useRoute()
const router = useRouter()

const dataId = ref<number>(0)
const loading = ref(true)
const formData = ref<any>({})
/**
 * 页面加载
 */
onMounted(() => {
  dataId.value = Number(route.params.id) ?? 0
  getDataInfo()
})

// 获取详情
function getDataInfo() {
  loading.value = true
  api.get('api/Contract/get/info', { params: { id: dataId.value } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      formData.value = res.Data
    }
  })
}

// 编辑
function goEdit() {
  router.push({
    name: router.currentRoute.value.meta.editPageName as string,
    params: {
      id: dataId.value,
    },
  })
}

// 返回列表页
function goBack(refreshList?: boolean) {
  if (refreshList) {
    eventBus.emit(router.currentRoute.value.meta.eventBusName as string)
  }
  router.push({ name: router.currentRoute.value.meta.listPageName as string as string })
}
</script>

<template>
  <div class="form-show">
    <FaPageMain title="基本信息">
      <el-descriptions title="" :column="2" label-width="140" border>
        <el-descriptions-item label="标题">
          {{ formData.Name }}
        </el-descriptions-item>
        <el-descriptions-item label="合同类型">
          {{ formData.CTypeName }}
        </el-descriptions-item>

        <el-descriptions-item label="签订日期">
          {{ formData.SignDate ? dayjs(formData.SignDate).format('YYYY-MM-DD') : '/' }}
        </el-descriptions-item>
        <el-descriptions-item label="金额(￥)">
          {{ formData.Value }}
        </el-descriptions-item>

        <el-descriptions-item label="省市区">
          {{ formData.RegionFull }}
        </el-descriptions-item>
        <el-descriptions-item label="详细地址">
          {{ formData.RegionAddress }}
        </el-descriptions-item>

        <el-descriptions-item label="备注" :span="2">
          <div class="el-descriptions-item-long-text" v-html="formData.Remark" />
        </el-descriptions-item>

        <el-descriptions-item label="图片" :span="2">
          <ImagesPreview v-model:files="formData.AttachList" />
        </el-descriptions-item>

        <el-descriptions-item label="附件" :span="2">
          <FilePreview v-model:files="formData.AttachList" />
        </el-descriptions-item>

        <el-descriptions-item label="创建人">
          {{ formData.CreatedUserName }}
        </el-descriptions-item>
        <el-descriptions-item label="创建时间">
          {{ formData.CreatedTime }}
        </el-descriptions-item>
        <el-descriptions-item label="最后修改人">
          {{ formData.UpdatedUserName }}
        </el-descriptions-item>
        <el-descriptions-item label="最后修改时间">
          {{ formData.UpdatedTime }}
        </el-descriptions-item>
      </el-descriptions>
    </FaPageMain>
    <FaPageMain title="明细信息">
      <el-table :data="formData.ItemList" border>
        <el-table-column label="序号" type="index" width="60" align="center" />
        <el-table-column label="名称" prop="Name" min-width="120" align="center" show-overflow-tooltip />
        <el-table-column label="单价" prop="Price" width="200" align="center" show-overflow-tooltip />
        <el-table-column label="数量" prop="Amount" width="200" align="center" show-overflow-tooltip />
        <el-table-column label="金额" prop="Value" width="200" align="center" show-overflow-tooltip />
        <el-table-column label="要求" prop="Remark" min-width="180" align="center" show-overflow-tooltip />
      </el-table>
    </FaPageMain>

    <FaFixedBar position="bottom" class="flex gap-4 justify-center">
      <ElButton size="large" @click="goBack(false)">
        返回
      </ElButton>
      <ElButton v-auth="`${router.currentRoute.value.meta.authPrefix}.edit`" type="primary" size="large" @click="goEdit">
        编辑
      </ElButton>
    </FaFixedBar>
  </div>
</template>
