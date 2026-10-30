<script setup lang="ts">
defineOptions({
  name: 'MaterialStockIndex',
})

const pageQuery = ref({
  Name: '',
  Brand: '',
})
</script>

<template>
  <div>
    <FaPageMain>
      <el-alert class="mb-4" type="info" :closable="false" show-icon>
        <template #title>
          原料库存（页面骨架）
        </template>
        <template #default>
          当前仅提供页面框架，后续将按原料维度汇总采购入库数量，并支持安全库存预警。
        </template>
      </el-alert>

      <div class="table-tool">
        <ul class="filter-container">
          <li class="filter-item">
            <label>原料名称</label>
            <el-input v-model="pageQuery.Name" clearable placeholder="请输入" />
          </li>
          <li class="filter-item">
            <label>品牌</label>
            <el-input v-model="pageQuery.Brand" clearable placeholder="请输入" />
          </li>
        </ul>
        <div class="btn-container">
          <el-button disabled>
            <template #icon>
              <FaIcon name="i-ep:refresh" />
            </template>
            刷新
          </el-button>
        </div>
      </div>

      <el-table :data="[]" stripe border height="calc(100vh - 310px)">
        <el-table-column type="selection" width="45" align="center" />
        <el-table-column label="原料名称" prop="Name" min-width="180" align="center" show-overflow-tooltip />
        <el-table-column label="规格型号" prop="Spec" min-width="140" align="center" show-overflow-tooltip />
        <el-table-column label="单位" prop="Unit" width="100" align="center" />
        <el-table-column label="品牌" prop="Brand" min-width="140" align="center" show-overflow-tooltip />
        <el-table-column label="库存数量" prop="StockAmount" width="140" align="right" />
        <el-table-column label="安全库存" prop="SafeAmount" width="140" align="right" />
        <el-table-column label="存放位置" prop="Location" min-width="160" align="center" show-overflow-tooltip />
        <el-table-column label="更新时间" prop="UpdatedTime" width="160" align="center" />
        <template #empty>
          <el-empty description="暂无数据，功能开发中" :image-size="90" />
        </template>
      </el-table>
    </FaPageMain>
  </div>
</template>
