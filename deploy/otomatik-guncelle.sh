#!/usr/bin/env bash
# Çukurova Gönüllü · otomatik sunucu güncellemesi
# GitHub'a yeni sürüm gelince sunucuyu kendiliğinden günceller. Cron ile 10 dakikada bir çalışır:
#   */10 * * * * /opt/cukurova-gonullu/deploy/otomatik-guncelle.sh >> /var/log/kizilay-guncelle.log 2>&1
set -euo pipefail
KOK=/opt/cukurova-gonullu
cd "$KOK"

# Aynı anda iki güncelleme çalışmasın
exec 9>/tmp/cukurova-guncelle.kilit
flock -n 9 || exit 0

git fetch -q origin main
YEREL=$(git rev-parse HEAD)
UZAK=$(git rev-parse origin/main)
[ "$YEREL" = "$UZAK" ] && exit 0

DEGISEN=$(git diff --name-only "$YEREL" "$UZAK")
git merge -q --ff-only origin/main

if echo "$DEGISEN" | grep -qE '^(server/|deploy/docker-compose\.yml)'; then
  echo "$(date '+%F %T') yeni sürüm: ${YEREL:0:7} -> ${UZAK:0:7}, önce yedek alınıyor"
  "$KOK/deploy/yedek-al.sh" || echo "$(date '+%F %T') UYARI: yedek alınamadı"
  cd "$KOK/deploy"
  docker compose up -d --build
  docker image prune -f >/dev/null || true
  for i in $(seq 1 12); do
    if curl -fsS "http://127.0.0.1:${API_PORT:-5081}/saglik" >/dev/null 2>&1; then
      echo "$(date '+%F %T') güncelleme tamam, sistem ayakta"; exit 0
    fi
    sleep 5
  done
  echo "$(date '+%F %T') UYARI: güncelleme sonrası sağlık kontrolü cevap vermedi (docker compose logs api)"
else
  echo "$(date '+%F %T') ${UZAK:0:7}: yalnızca masaüstü/APK değişti, sunucuda derleme gerekmedi"
fi
