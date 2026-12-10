#!/usr/bin/env bash
# Publish a self-contained Linux build of the web app.
# Usage: [VERSION=x.y.z] scripts/publish.sh [output-dir] [runtime]   (defaults: ./Release, linux-x64)
# The SQLite DB in the output dir is never touched, so republishing keeps live data.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
out="${1:-$root/Release}"
rid="${2:-linux-x64}"

dotnet publish "$root/src/PrayerDisplay.Web/PrayerDisplay.Web.csproj" \
  -c Release -r "$rid" --self-contained true -o "$out" \
  ${VERSION:+-p:Version="$VERSION"}

echo "Published to $out"
echo "Run: cd \"$out\" && ASPNETCORE_URLS=http://0.0.0.0:5000 ./PrayerDisplay.Web"
