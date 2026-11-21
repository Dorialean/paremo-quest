# Сборка VK Mini App и раздача статики через nginx.
# Контекст сборки — корень репозитория (см. docker-compose.yml), поэтому пути
# указываются относительно него: frontend/... и nginx/....

# --- Этап сборки фронтенда ---
FROM node:20-alpine AS build
WORKDIR /app

# Базовый URL API для клиентской сборки.
# По умолчанию пустое значение => относительные пути (/api/...), которые
# проксирует nginx на контейнер api. Для раздельного хостинга можно передать
# абсолютный URL, например VITE_API_URL=https://api.example.com.
ARG VITE_API_URL=""
ENV VITE_API_URL=$VITE_API_URL

# Копируем манифесты и ставим зависимости с учётом package-lock.json (npm ci).
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci

# Копируем исходники и собираем production-бандл в /app/dist.
COPY frontend/ ./
RUN npm run build

# --- Этап раздачи статики ---
FROM nginx:1.27-alpine
# Конфигурация nginx (раздача статики + прокси /api на контейнер api).
COPY nginx/default.conf /etc/nginx/conf.d/default.conf
# Готовый бандл Mini App.
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]