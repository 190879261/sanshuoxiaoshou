# 项目规则

## 磁盘使用约定（强制）

- 所有安装、下载、构建产物、数据目录一律放在 **G 盘**，禁止写入 C 盘。
- Docker 相关统一在 `G:\Docker\` 下管理：
  - `G:\Docker\data\` —— Docker 数据盘（WSL2 虚拟磁盘）
  - `G:\Docker\images\` —— 镜像离线包（tar）
- 包管理器缓存放在 G 盘（已有 `G:\.pnpm-store`）。
- 临时脚本、日志放 `G:\sale-docker\_tmp\`，用完即删。
- 下载的安装包（WSL、Docker、Node 等）统一放 G 盘，安装完成后删除安装包。
- 需要写入 C 盘的操作必须先说明原因并取得确认。