#!/usr/bin/env bash
# Gece yedeği: veritabanı + fotoğraf/video/imzalar. 14 günden eski yedekler silinir.
# Kurulum (her gece 03:15):  sudo crontab -e  →  15 3 * * * /opt/cukurova-gonullu/deploy/yedek-al.sh >> /var/log/cukurova-yedek.log 2>&1
set -euo pipefail

KLASOR="$(cd "$(dirname "$0")" && pwd)"
YEDEK_KOK="${YEDEK_KOK:-/var/yedek/cukurova-gonullu}"
SAKLA_GUN="${SAKLA_GUN:-14}"
TARIH="$(date +%Y-%m-%d_%H%M)"
HEDEF="$YEDEK_KOK/$TARIH"

mkdir -p "$HEDEF"
cd "$KLASOR"

echo "[$(date)] Yedek başlıyor → $HEDEF"

# 1) Veritabanı
docker compose exec -T db pg_dump -U gonullu -d cukurova_gonullu --format=custom > "$HEDEF/veritabani.dump"

# 2) Medya (sadece değişenleri kopyalamak için rsync ile tek bir 'son' klasörü güncel tutulur)
MEDYA_KAYNAK="$(docker volume inspect cukurova-gonullu_medya --format '{{ .Mountpoint }}')"
mkdir -p "$YEDEK_KOK/medya-son"
rsync -a --delete "$MEDYA_KAYNAK/" "$YEDEK_KOK/medya-son/"

# 3) Eski veritabanı yedeklerini temizle
find "$YEDEK_KOK" -mindepth 1 -maxdepth 1 -type d -name '20*' -mtime +"$SAKLA_GUN" -exec rm -rf {} +

BOYUT="$(du -sh "$HEDEF" | cut -f1)"
echo "[$(date)] Yedek tamam ($BOYUT)"

# Geri yükleme:
#   docker compose exec -T db pg_restore -U gonullu -d cukurova_gonullu --clean --if-exists < /var/yedek/cukurova-gonullu/<TARIH>/veritabani.dump
