#!/usr/bin/env bash
# ============================================================
# 三硕销售管理系统 - Ubuntu 虚拟机 Docker 部署脚本
#
# 职责:
#   1. 导入 Windows 侧导出的镜像 (虚拟机内无需联网构建)
#   2. 把 Windows 的 SMB 共享挂载到本地, 供 api 容器挂载同一份附件目录
#   3. 用 .env.ubuntu 启动 api + web 两个容器
#
# 前置条件:
#   - 已安装 docker 与 docker compose 插件
#   - 虚拟机网卡为桥接模式, 能访问 Windows 的 3306 与 445
#   - 已创建 SMB 凭据文件 (见下方 SMB_CRED)
#
# 用法:
#   sudo chmod +x deploy-ubuntu.sh
#   sudo ./deploy-ubuntu.sh
# ============================================================

set -euo pipefail

DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$DIR"

ENV_FILE=".env.ubuntu"
IMAGE_TAR="images/sale-images.tar"
SMB_CRED="/opt/sale/.smbcred"
SMB_SHARE="sale-uploads"

info() { echo -e "\n>>> $*"; }
ok()   { echo "    OK  $*"; }
warn() { echo "    !!  $*"; }

[ -f "$ENV_FILE" ] || { echo "缺少 $ENV_FILE"; exit 1; }

# 从 .env 读取变量 (值里可能含 = 与分号, 所以只切第一个 =)
get_env() {
  grep -E "^$1=" "$ENV_FILE" | head -n 1 | cut -d'=' -f2- | sed -e 's/^"//' -e 's/"$//'
}

WEB_PORT="$(get_env WEB_PORT)"
UPLOAD_DIR="$(get_env UPLOAD_DIR)"
LOG_DIR="$(get_env LOG_DIR)"
CONN_STR="$(get_env DB_CONNECTION_STRING)"
DB_HOST="$(printf '%s' "$CONN_STR" | sed -e 's/.*Data Source=//' -e 's/;.*//')"

echo "=============================================="
echo " 三硕销售管理系统 - Docker 部署 (Ubuntu 虚拟机)"
echo " 前端端口 : $WEB_PORT"
echo " 附件目录 : $UPLOAD_DIR"
echo " 数据库   : $DB_HOST:3306"
echo "=============================================="

# ---------- 1. Docker 检查 ----------
info "[1/5] 检查 Docker"
command -v docker >/dev/null 2>&1 || { echo "未安装 docker, 请先 apt install docker.io docker-compose-v2"; exit 1; }
docker info >/dev/null 2>&1 || { echo "Docker 服务未运行, 请执行 systemctl start docker"; exit 1; }
docker compose version >/dev/null 2>&1 || { echo "缺少 docker compose 插件"; exit 1; }
ok "$(docker --version)"

# ---------- 2. 导入镜像 ----------
info "[2/5] 导入镜像"
if [ -f "$IMAGE_TAR" ]; then
  if docker image inspect sale-api:1.0 >/dev/null 2>&1 && docker image inspect sale-web:1.0 >/dev/null 2>&1 && docker image inspect gotenberg/gotenberg:8 >/dev/null 2>&1; then
    ok "镜像已存在, 跳过导入"
  else
    echo "    正在导入 $(basename "$IMAGE_TAR") (约需 1-3 分钟)..."
    docker load -i "$IMAGE_TAR"
    ok "镜像导入完成"
  fi
else
  warn "未找到 $IMAGE_TAR"
  warn "如本机可联网, 可改为从源码构建:"
  warn "  docker build -t sale-api:1.0 <项目>/salemanager-api"
  warn "  docker build -t sale-web:1.0 <项目>/salemanager-om-new"
  warn "  docker pull gotenberg/gotenberg:8   # PDF 导出依赖"
fi

# ---------- 3. 挂载共享附件目录 ----------
info "[3/5] 挂载 Windows 共享目录"
if mountpoint -q "$UPLOAD_DIR" 2>/dev/null; then
  ok "$UPLOAD_DIR 已挂载"
else
  if [ -f "$SMB_CRED" ]; then
    mkdir -p "$UPLOAD_DIR"
    mount -t cifs "//$DB_HOST/$SMB_SHARE" "$UPLOAD_DIR" \
      -o "credentials=$SMB_CRED,vers=3.0,uid=0,gid=0,file_mode=0777,dir_mode=0777" \
      || { warn "SMB 挂载失败, 请检查凭据与 445 端口"; exit 1; }
    ok "已挂载 //$DB_HOST/$SMB_SHARE -> $UPLOAD_DIR"
  else
    warn "未找到凭据文件 $SMB_CRED, 无法挂载共享目录"
    echo "    请先执行:"
    echo "      sudo mkdir -p /opt/sale"
    echo "      sudo tee $SMB_CRED >/dev/null <<'EOF'"
    echo "      username=<Windows 用户名>"
    echo "      password=<Windows 密码>"
    echo "      EOF"
    echo "      sudo chmod 600 $SMB_CRED"
    echo "      sudo mount -t cifs //$DB_HOST/$SMB_SHARE $UPLOAD_DIR -o credentials=$SMB_CRED,vers=3.0,uid=0,gid=0,file_mode=0777,dir_mode=0777"
    exit 1
  fi
fi
mkdir -p "$LOG_DIR"

# ---------- 4. 数据库连通性 ----------
info "[4/5] 检查数据库连通性"
if timeout 3 bash -c "cat < /dev/null > /dev/tcp/$DB_HOST/3306" 2>/dev/null; then
  ok "$DB_HOST:3306 可连通"
else
  warn "$DB_HOST:3306 连不上, 请检查 Windows 防火墙 3306 与 MySQL bind-address"
  exit 1
fi

# ---------- 5. 启动 ----------
info "[5/5] 启动容器"
docker compose --env-file "$ENV_FILE" up -d
sleep 5
docker compose --env-file "$ENV_FILE" ps

PUBLIC_URL="$(get_env PUBLIC_BASE_URL)"
echo ""
echo "=============================================="
echo " Ubuntu 部署完成"
echo "----------------------------------------------"
echo " 访问地址: $PUBLIC_URL"
echo " 接口文档: $PUBLIC_URL/doc"
echo " 查看日志: docker logs -f sale-api"
echo " 停止服务: docker compose --env-file $ENV_FILE down"
echo "----------------------------------------------"
echo " 提示: 重启虚拟机后需重新挂载共享目录, 可写入 /etc/fstab:"
echo "   //$DB_HOST/$SMB_SHARE  $UPLOAD_DIR  cifs  credentials=$SMB_CRED,vers=3.0,uid=0,gid=0,file_mode=0777,dir_mode=0777,_netdev  0 0"
echo "=============================================="