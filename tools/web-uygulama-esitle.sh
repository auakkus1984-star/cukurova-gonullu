#!/bin/sh
# APK'nın web arayüzünü sunucudaki /uygulama (iPhone ve tarayıcı sürümü) klasörüne kopyalar.
# APK arayüzünde değişiklik yaptıktan sonra çalıştırın: sh tools/web-uygulama-esitle.sh
set -e
cd "$(dirname "$0")/.."
KAYNAK=mobile/android/app/src/main/assets/web
HEDEF=server/CukurovaGonullu.Api/wwwroot/uygulama
rm -rf "$HEDEF" && mkdir -p "$HEDEF" && cp -r "$KAYNAK"/. "$HEDEF"/
echo "Eşitlendi: $HEDEF"
