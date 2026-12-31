FROM node:24-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

FROM nginx:stable-alpine
ARG APK_UPGRADE_EPOCH=0
RUN : "${APK_UPGRADE_EPOCH}" && apk upgrade --no-cache \
    && sed -i '/^user /d' /etc/nginx/nginx.conf \
    && sed -i 's|^pid .*;|pid /tmp/nginx.pid;|' /etc/nginx/nginx.conf \
    && sed -i '/^http {/a \    proxy_temp_path /tmp/proxy_temp;' /etc/nginx/nginx.conf \
    && sed -i '/^http {/a \    client_body_temp_path /tmp/client_temp;' /etc/nginx/nginx.conf \
    && sed -i '/^http {/a \    fastcgi_temp_path /tmp/fastcgi_temp;' /etc/nginx/nginx.conf \
    && sed -i '/^http {/a \    uwsgi_temp_path /tmp/uwsgi_temp;' /etc/nginx/nginx.conf \
    && sed -i '/^http {/a \    scgi_temp_path /tmp/scgi_temp;' /etc/nginx/nginx.conf \
    && rm -f /etc/nginx/conf.d/default.conf \
    && chown -R 101:101 /var/cache/nginx /etc/nginx/conf.d
USER 101
ENV WEB_PORT=8091
ENV API_PORT=8090
ENV S3_PUBLIC_ORIGIN=""
COPY nginx/templates/ /etc/nginx/templates/
COPY --chown=root:root --chmod=755 nginx/docker-entrypoint.d/40-runtime-config.sh /docker-entrypoint.d/40-runtime-config.sh
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 8091
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 CMD wget -qO- "http://127.0.0.1:${WEB_PORT}/" >/dev/null || exit 1
