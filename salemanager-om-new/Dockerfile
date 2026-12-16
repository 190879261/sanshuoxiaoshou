# ============================================================
# 三硕销售管理系统 - 前端镜像
# 构建上下文必须是仓库根目录 (salemanager-om-new), 不能只传 apps/app1
# 原因: 这是 pnpm workspace (pnpm-workspace.yaml + catalog 协议),
#       缺少 packages/* 子包会导致依赖解析失败
# ============================================================

FROM node:24 AS build

WORKDIR /src

# CI=true : 关闭交互式提示
# npm_config_verify_deps_before_run : pnpm-workspace.yaml 里是 prompt, 容器内必须改成 none, 否则会卡住
ENV CI=true \
    NODE_OPTIONS=--max-old-space-size=4096 \
    npm_config_verify_deps_before_run=none \
    SKIP_SIMPLE_GIT_HOOKS=1

# 镜像源可覆盖: docker build --build-arg NPM_REGISTRY=https://registry.npmjs.org ...
ARG NPM_REGISTRY=https://registry.npmmirror.com
RUN npm config set registry $NPM_REGISTRY \
 && npm i -g pnpm@11.9.0

COPY . .

# 仓库 .npmrc 里写死了 store-dir=E:\.pnpm-store (Windows 路径), Linux 下无效,
# 追加一行覆盖 (npmrc 中后出现的配置项优先)
RUN printf 'store-dir=/pnpm-store\n' >> .npmrc

RUN pnpm install --frozen-lockfile

RUN pnpm --filter app1 build

FROM nginx:alpine AS final

COPY docker/nginx-main.conf /etc/nginx/nginx.conf
COPY docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/apps/app1/dist /usr/share/nginx/html

EXPOSE 80