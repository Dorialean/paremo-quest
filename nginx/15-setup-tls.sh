#!/bin/sh
# =============================================================================
# Подготовка TLS-сертификатов для nginx перед стартом.
# Запускается автоматически из /docker-entrypoint.d/ ДО запуска nginx.
#
# Логика:
#   1) Если в /etc/letsencrypt/live/${WEB_DOMAIN}/ есть реальный сертификат
#      Let's Encrypt — создаём симлинки /etc/nginx/certs/{fullchain,privkey}.pem
#      на него.
#   2) Иначе (домен не задан / сертификат ещё не выпущен) — генерируем
#      self-signed заглушку, чтобы nginx мог стартовать локально по HTTPS.
#      Для боевого VK такая заглушка НЕ подходит — нужен реальный сертификат.
#
# Важно: файлы /etc/nginx/certs/* пересоздаются при каждом старте контейнера,
# поэтому реальный сертификат подхватывается после `docker compose up -d`
# (или перезапуска web), как только он выпущен на хосте.
# =============================================================================
set -eu

DOMAIN="${WEB_DOMAIN:-localhost}"
CERT_DIR="/etc/nginx/certs"
LE_LIVE="/etc/letsencrypt/live/${DOMAIN}"

mkdir -p "$CERT_DIR"

if [ -f "${LE_LIVE}/fullchain.pem" ] && [ -f "${LE_LIVE}/privkey.pem" ]; then
    echo "[tls] Использую сертификат Let's Encrypt для ${DOMAIN}"
    ln -sf "${LE_LIVE}/fullchain.pem" "${CERT_DIR}/fullchain.pem"
    ln -sf "${LE_LIVE}/privkey.pem"   "${CERT_DIR}/privkey.pem"
else
    echo "[tls] Сертификат для '${DOMAIN}' не найден в ${LE_LIVE} — генерирую self-signed заглушку." >&2
    echo "[tls] Для продакшена выпустите сертификат: см. scripts/certbot-init.sh" >&2
    openssl req -x509 -nodes -newkey rsa:2048 -days 365 \
        -keyout "${CERT_DIR}/privkey.pem" \
        -out "${CERT_DIR}/fullchain.pem" \
        -subj "/CN=${DOMAIN}" >/dev/null 2>&1
fi

chmod 644 "${CERT_DIR}/fullchain.pem" 2>/dev/null || true
chmod 600 "${CERT_DIR}/privkey.pem" 2>/dev/null || true

exit 0
