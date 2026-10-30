<script setup lang="ts">
defineOptions({
  name: 'ImagesPreview',
})

const props = withDefaults(
  defineProps<{
    files: any[]
    width?: string | number
    height?: string | number
  }>(),
  {
    // files: () => [],
    width: '80px',
    height: '80px',
  },
)

const realWidth = computed(() => {
  return typeof props.width === 'string' ? props.width : `${props.width}px`
})

const realHeight = computed(() => {
  return typeof props.height === 'string' ? props.height : `${props.height}px`
})

const previewList = computed(() => props.files.map(x => x.FileWebPath))
</script>

<template>
  <el-image
    v-for="(item, index) in (files || [])" :key="index" :src="item.FileWebPath" fit="cover"
    :style="`width:${realWidth};height:${realHeight};`" :preview-src-list="previewList" :initial-index="index"
  >
    <template #error>
      <div class="image-slot">
        <FaIcon name="image-load-fail" />
      </div>
    </template>
  </el-image>
</template>

<style scoped>
.el-image {
  margin-right: 10px;
  background-color: #ebeef5;
  border-radius: 5px;
  box-shadow: 0 0 5px 1px #ccc;

  :deep(.el-image__inner) {
    cursor: pointer;
    transition: all 0.3s;

    &:hover {
      transform: scale(1.2);
    }
  }

  :deep(.image-slot) {
    display: flex;
    align-items: center;
    justify-content: center;
    width: 100%;
    height: 100%;
    font-size: 30px;
    color: #909399;
  }
}
</style>
