<script setup lang="ts">
defineOptions({
  name: 'FilePreview',
})

const props = withDefaults(
  defineProps<{
    files: any[]
  }>(),
  {
    // files: () => [],
  },
)
</script>

<template>
  <div class="attachList">
    <ul class="ec-form-img-list">
      <li v-for="(item, index) in props.files" :key="index">
        <a :href="item.FileWebPath" target="_blank">
          <FaIcon name="i-ep:document" />
          {{ item.FileName }}
        </a>
      </li>
    </ul>
  </div>
</template>

<style scoped>
.attachList {
  width: 100%;

  .ec-form-img-list {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    width: 100%;
    padding: 0;
    margin: 0;
    list-style: none;

    li {
      margin-right: 40px;
      text-align: left;

      a {
        font-size: 14px;
        color: #0076ff;
        text-decoration: none;
      }
    }
  }
}
</style>
