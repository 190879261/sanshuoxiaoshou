<script setup lang="ts">
import api from '@/api'
import { toChineseNumber } from '@/utils/common'
import dayjs from '@/utils/dayjs'
import eventBus from '@/utils/eventBus'
// import { ElMessage, ElMessageBox } from 'element-plus'

defineOptions({
  name: 'OrderSaleShow',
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
  api.get('api/OrderSale/get/info', { params: { id: dataId.value } }).then((res: any) => {
    loading.value = false
    if (res.Succeeded) {
      formData.value = res.Data
    }
  })
}

// 编辑
// function goEdit() {
//   router.push({
//     name: router.currentRoute.value.meta.editPageName as string,
//     params: {
//       id: dataId.value,
//     },
//   })
// }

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
        <el-descriptions-item label="订单编号" width="400">
          {{ formData.Code }}
        </el-descriptions-item>
        <el-descriptions-item label="订单名称">
          {{ formData.Name }}
        </el-descriptions-item>

        <el-descriptions-item label="规格型号" :span="2">
          {{ formData.Spec }}
        </el-descriptions-item>

        <el-descriptions-item label="客户名称">
          {{ formData.CustomerName }}
        </el-descriptions-item>
        <el-descriptions-item label="联系信息">
          {{ formData.CustomerContactName }} / {{ formData.CustomerContactPhone }}
        </el-descriptions-item>

        <el-descriptions-item label="送货方式">
          {{ formData.DeliveryMode }}
        </el-descriptions-item>
        <el-descriptions-item label="送货地址">
          {{ formData.DeliveryAddress }}
        </el-descriptions-item>

        <el-descriptions-item label="日期" :span="2">
          {{ formData.OrderDate ? dayjs(formData.OrderDate).format('YYYY-MM-DD') : '/' }}
        </el-descriptions-item>

        <el-descriptions-item label="合计金额(￥)">
          {{ formData.TotalPrice }}
        </el-descriptions-item>
        <el-descriptions-item label="税率">
          <el-text>
            {{ formData.TaxRate }}
          </el-text>
        </el-descriptions-item>
        <el-descriptions-item label="税额(￥)">
          <el-text>{{ formData.TaxValue }}</el-text>
        </el-descriptions-item>
        <el-descriptions-item label="含税总价(￥)">
          <el-text type="success">
            {{ formData.IncludedTaxValue }}
          </el-text>
        </el-descriptions-item>

        <el-descriptions-item label="优惠金额(￥)">
          {{ formData.Balance }}
        </el-descriptions-item>
        <el-descriptions-item label="订单金额(￥)" :span="2">
          <el-text type="success">
            {{ formData.OrderPrice }}
          </el-text>
        </el-descriptions-item>

        <el-descriptions-item label="发货人">
          {{ formData.DeliveryMan }}
        </el-descriptions-item>
        <el-descriptions-item label="签收人">
          {{ formData.SignMan }}
        </el-descriptions-item>

        <el-descriptions-item label="备注" :span="2">
          <div class="el-descriptions-item-long-text" v-html="formData.Remark" />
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
    <FaPageMain title="产品信息">
      <div class="flex flex-col gap-3">
        <el-card v-for="(group, gIndex) in formData.ItemList" :key="gIndex" shadow="hover">
          <template #header>
            <div class="flex items-center justify-between">
              <div class="flex">
                <span>{{ toChineseNumber(Number(gIndex) + 1) }}、{{ group.Name }}</span>
              </div>
            </div>
          </template>

          <el-table :data="group.ItemList" border>
            <el-table-column label="序号" type="index" width="60" align="center" />
            <el-table-column label="名称" prop="Name" min-width="200" align="center" show-overflow-tooltip />
            <el-table-column label="品牌" prop="Brand" min-width="120" align="center" show-overflow-tooltip />
            <el-table-column label="规格型号" prop="Spec" min-width="120" align="center" show-overflow-tooltip />
            <el-table-column label="技术参数" prop="TechParam" min-width="240" align="center" show-overflow-tooltip />
            <el-table-column label="单位" prop="Unit" width="100" align="center" show-overflow-tooltip />
            <el-table-column label="数量" prop="Amount" width="100" align="center" show-overflow-tooltip />
            <el-table-column label="单价" prop="Price" width="140" align="center" show-overflow-tooltip />
            <el-table-column label="金额" prop="Value" width="140" align="center" show-overflow-tooltip />
            <!-- <el-table-column label="备注" prop="Remark" min-width="180" align="center" show-overflow-tooltip /> -->
          </el-table>
          <template #footer>
            <div class="px-[15px] py-[0] flex justify-between">
              <div>
                小计
              </div>
              <div class="mr-[30px]">
                ￥ {{ group.TotalPrice }}
              </div>
            </div>
          </template>
        </el-card>

        <div class="w-[800px]">
          <el-descriptions title="" :column="4" label-width="110" border>
            <el-descriptions-item label="合计(￥)">
              <el-text>
                {{ formData.TotalPrice }}
              </el-text>
            </el-descriptions-item>
            <el-descriptions-item label="税率">
              <el-text>
                {{ formData.TaxRate }}
              </el-text>
            </el-descriptions-item>
            <el-descriptions-item label="税额(￥)">
              <el-text>{{ formData.TaxValue }}</el-text>
            </el-descriptions-item>
            <el-descriptions-item label="含税总价(￥)">
              <el-text type="success">
                {{ formData.IncludedTaxValue }}
              </el-text>
            </el-descriptions-item>

            <el-descriptions-item label="优惠金额(￥)">
              <el-text type="success">
                {{ formData.Balance }}
              </el-text>
            </el-descriptions-item>
            <el-descriptions-item label="订单金额(￥)">
              <el-text type="success">
                {{ formData.OrderPrice }}
              </el-text>
            </el-descriptions-item>
          </el-descriptions>
        </div>
      </div>
    </FaPageMain>

    <FaFixedBar position="bottom" class="flex gap-4 justify-center">
      <ElButton size="large" @click="goBack(false)">
        返回
      </ElButton>
      <!-- <ElButton v-auth="`${router.currentRoute.value.meta.authPrefix}.edit`" type="primary" size="large" @click="goEdit">
        编辑
      </ElButton> -->
    </FaFixedBar>
  </div>
</template>
