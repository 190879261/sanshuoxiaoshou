<script setup lang="ts">
defineOptions({
  name: 'PurchaseListIndex',
})

const pageQuery = ref({
  Code: '',
  SupplierName: '',
  Status: null as number | null,
})

const statusOptions = [
  { label: '待入库', value: 1 },
  { label: '部分入库', value: 2 },
  { label: '已完成', value: 3 },
]
</script>

<template>
  <div>
    <FaPageMain>
      <el-alert class="mb-4" type="info" :closable="false" show-icon>
        <template #title>
          采购列表（页面骨架）
        </template>
        <template #default>
          当前仅提供页面框架，后续将展示由采购申请审批通过后生成的采购单，并在入库后同步原料库存。
        </template>
      </el-alert>

      <div class="table-tool">
        <ul class="filter-container">
          <li class="filter-item">
            <label>采购单号</label>
            <el-input v-model="pageQuery.Code" clearable placeholder="请输入" />
          </li>
          <li class="filter-item">
            <label>供应商</label>
            <el-input v-model="pageQuery.SupplierName" clearable placeholder="请输入" />
          </li>
          <li class="filter-item">
            <label>状态</label>
            <el-select v-model="pageQuery.Status" clearable placeholder="请选择" class="w-40">
              <el-option v-for="item in statusOptions" :key="item.value" :label="item.label" :value="item.value" />
            </el-select>
          </li>
        </ul>
        <div class="btn-container">
          <el-button type="primary" disabled>
            <template #icon>
              <FaIcon name="i-ep:plus" />
            </template>
            添加
          </el-button>
        </div>
      </div>

      <el-table :data="[]" stripe border height="calc(100vh - 310px)">
        <el-table-column type="selection" width="45" align="center" />
        <el-table-column label="采购单号" prop="Code" min-width="160" align="center" />
        <el-table-column label="采购名称" prop="Name" min-width="180" align="center" show-overflow-tooltip />
        <el-table-column label="供应商" prop="SupplierName" min-width="160" align="center" show-overflow-tooltip />
        <el-table-column label="采购日期" prop="PurchaseDate" width="140" align="center" />
        <el-table-column label="采购金额" prop="Amount" width="140" align="right" />
        <el-table-column label="状态" prop="StatusName" width="110" align="center" />
        <el-table-column label="备注" prop="Remark" min-width="200" align="center" show-overflow-tooltip />
        <el-table-column label="创建时间" prop="CreatedTime" width="160" align="center" />
        <template #empty>
          <el-empty description="暂无数据，功能开发中" :image-size="90" />
        </template>
      </el-table>
    </FaPageMain>
  </div>
</template>
