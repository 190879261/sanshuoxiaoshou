<script setup lang="ts">
const userStore = useAppAccountStore()
// function open(url: string) {
//   window.open(url, '_blank')
// }
</script>

<template>
  <div>
    <el-row>
      <el-col>
        <FaPageMain>
          <div class="user-info">
            <div class="user-name">
              {{ userStore.userInfo.UserName }}，欢迎进入后台管理系统
            </div>
            <div class="user-time">
              登录时间：{{ userStore.userInfo.LastLoginTime }}
            </div>
          </div>
        </FaPageMain>
      </el-col>
    </el-row>
  </div>
</template>

<style scoped>
.user-info {
  display: ruby;
}

.user-name {
  margin-bottom: 10px;
  font-size: 20px;
  font-weight: bold;
  color: #333;
}

.user-time {
  margin-left: 10px;
  font-size: 12px;

  /* color: aliceblue; */
}
</style>
