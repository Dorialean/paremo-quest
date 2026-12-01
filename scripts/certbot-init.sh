#!/usr/bin/env bash
# =============================================================================
# Выпуск/обновление сертификата Let's Encrypt (HTTP-01, webroot) для ParemoQuest.
#
# Предусловия:
#   1) Домен из .env (WEB_DOMAIN) уже указывает A-записью на IP сервера.
#   2) Порт 80 доступен извне.
#   3) Стек запущен (контейнер web отдаёт ACME challenge из ./certbot/www).
#
# Использование:
#   cd /opt/paremo-quest/paremo-quest
#   sudo bash scripts/certbot-init.sh
#
# После выпуска перезапустите web, чтобы nginx подхватил реальный сертификат
# (15-setup-tls.sh при старте создаст симлинки на /etc/letsencrypt):
#   docker compose up -d web
#
# Автопродление (cron, ~раз в сутки):
#   0 3 * * * certbot renew --quiet && docker exec paremo-quest-web nginx -s reload
# =============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
APP_DIR="$(dirname "$SCRIPT_DIR")"
cd "$APP_DIR"

# Читаем WEB_DOMAIN из .env (без экспорта всех остальных секретов).
if [ -f .env ]; then
  WEB_DOMAIN="$(grep -E '^WEB_DOMAIN=' .env | tail -n1 | cut -d= -f2-)"
  # Снимаем обрамляющие кавычки, если есть.
  WEB_DOMAIN="${WEB_DOMAIN%\"}"; WEB_DOMAIN="${WEB_DOMAIN#\"}"
  WEB_DOMAIN="${WEB_DOMAIN%\'}"; WEB_DOMAIN="${WEB_DOMAIN#\'}"
else
  echo "Не найден .env в $APP_DIR" >&2
  exit 1
fi

WEB_DOMAIN="${WEB_DOMAIN:-}"
if [ -z "$WEB_DOMAIN" ] || [ "$WEB_DOMAIN" = "localhost" ]; then
  echo "Задайте в .env реальный WEB_DOMAIN (не localhost) перед выпуском сертификата." >&2
  exit 1
fi

EMAIL="${CERTBOT_EMAIL:-}"
if [ -z "$EMAIL" ]; then
  read -r -p "Email для Let's Encrypt (уведомления об истечении): " EMAIL
fi

WEBROOT="$APP_DIR/certbot/www"
mkdir -p "$WEBROOT"

if ! command -v certbot >/dev/null 2>&1; then
  echo "certbot не найден. Установите: apt install -y certbot" >&2
  exit 1
fi

echo "==> Проверка DNS: $WEB_DOMAIN"
if ! getent hosts "$WEB_DOMAIN" >/dev/null 2>&1; then
  echo "Домен $WEB_DOMAIN не резолвится. Настройте A-запись и подождите распространения DNS." >&2
  exit 1
fi

echo "==> Выпуск сертификата для $WEB_DOMAIN (webroot: $WEBROOT)"
certbot certonly --webroot \
  -w "$WEBROOT" \
  -d "$WEB_DOMAIN" \
  --email "$EMAIL" \
  --agree-tos --no-eff-email \
  --keep-until-expiring

echo
echo "Готово. Перезапустите web, чтобы nginx подхватил сертификат:"
echo "  docker compose up -d web"
