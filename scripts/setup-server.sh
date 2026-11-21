#!/usr/bin/env bash
# =============================================================================
# Первичная настройка боевого сервера ParemoQuest:
#   1) установка Docker + Docker Compose plugin (Debian/Ubuntu);
#   2) клонирование репозитория;
#   3) создание .env из шаблона (секреты заполняет оператор);
#   4) первичный запуск стека.
#
# Использование от root или пользователя с парольным sudo:
#   bash scripts/setup-server.sh
#   nano .env                                   # заполнить секреты (см. .env.example)
#   docker compose up -d --build                # первичный подъём (локальная сборка)
#
# ПРИМЕЧАНИЕ: если вы используете CI/CD (docker compose pull), первичный заход
# делается один раз через --build, далее обновления идут по pull из Docker Hub.
# =============================================================================
set -euo pipefail

REPO_URL="${REPO_URL:-git@github.com:Dorialean/paremo-quest.git}"
BRANCH="${BRANCH:-develop}"
APP_DIR="${APP_DIR:-$HOME/paremo-quest}"

echo "==> Проверка/установка Docker =="
if ! command -v docker >/dev/null 2>&1; then
  echo "Docker не найден — устанавливаю..."
  # Официальный скрипт установки (best-effort; требует sudo/root).
  curl -fsSL https://get.docker.com | sh
else
  echo "Docker уже установлен: $(docker --version)"
fi

echo "==> Проверка Docker Compose plugin =="
if ! docker compose version >/dev/null 2>&1; then
  echo "docker compose plugin не найден. Убедитесь, что установлен docker-compose-plugin."
  exit 1
fi

echo "==> Добавление пользователя в группу docker (если не root) =="
if [ "$(id -u)" -ne 0 ]; then
  sudo usermod -aG docker "$USER" || true
  echo "Пользователь $USER добавлен в группу docker. Выйдите и зайдите заново, чтобы применилось."
fi

echo "==> Клонирование/обновление репозитория в $APP_DIR =="
if [ -d "$APP_DIR/.git" ]; then
  echo "Репозиторий уже есть — обновляю."
  cd "$APP_DIR"
  git fetch origin
  git checkout "$BRANCH"
  git pull --ff-only origin "$BRANCH"
else
  mkdir -p "$(dirname "$APP_DIR")"
  git clone --branch "$BRANCH" "$REPO_URL" "$APP_DIR"
  cd "$APP_DIR"
fi

echo "==> Создание .env из шаблона =="
if [ ! -f "$APP_DIR/.env" ]; then
  cp "$APP_DIR/.env.example" "$APP_DIR/.env"
  echo "Создан $APP_DIR/.env — заполните секреты:"
  echo "  nano $APP_DIR/.env"
else
  echo ".env уже существует — пропускаю."
fi

echo
echo "Первичная настройка завершена. Далее на сервере:"
echo "  1) nano $APP_DIR/.env      # заполнить обязательные значения (!!! в шаблоне)"
echo "  2) cd $APP_DIR"
echo "  3) docker compose up -d --build     # локальная сборка (первый раз)"
echo "     # или, если есть CI/CD:  docker compose pull && docker compose up -d"
echo
echo "Проверка статуса: docker compose ps"