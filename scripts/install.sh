#!/usr/bin/env bash
# Install Prayer Display as a systemd service that starts on boot, restarts on crash,
# updates itself daily from the latest GitHub release, and sets the display URL as
# home page, startup page and bookmark in Chrome, Chromium, Brave, Edge and Firefox.
#
#   export RAW_URL=https://raw.githubusercontent.com/fathi-ch/prayer-display/main/scripts/install.sh
#   curl -fsSL $RAW_URL | sudo bash              install (admin password: imam)
#   curl -fsSL $RAW_URL | sudo ADMIN_PASSWORD='secret' bash     install with another password
#   curl -fsSL $RAW_URL | sudo bash -s -- -d     delete everything, database included, no backup
# Once installed:
#   sudo prayer-display-update                   update now
#   sudo prayer-display-update -d                delete everything
#
# Layout:
#   /opt/prayer-display/app          current release (replaced on update)
#   /var/lib/prayer-display          SQLite database (never touched by updates)
#   /etc/prayer-display.env          password, listen URL (never touched by updates)
set -euo pipefail

repo=fathi-ch/prayer-display
raw_url=${RAW_URL:-https://raw.githubusercontent.com/$repo/main/scripts/install.sh}
step=starting
dir=/opt/prayer-display
env_file=/etc/prayer-display.env
self=/usr/local/bin/prayer-display-update

state=/var/lib/prayer-display
units=/etc/systemd/system
browser_dirs="/etc/opt/chrome /etc/chromium /etc/brave /etc/opt/edge"
ff=/etc/firefox/policies/policies.json

local_url() { sed -n 's/^ASPNETCORE_URLS=//p' "$env_file" 2>/dev/null | sed 's/0\.0\.0\.0\|\*\|+/localhost/'; }

# Home page, startup page and a bookmark in every browser, via system policies.
browser_policies() {
  local url bookmark d
  url=$(local_url)
  bookmark="[{\"toplevel_name\":\"Prayer Display\"},{\"name\":\"Prayer Display\",\"url\":\"$url\"}]"
  for d in $browser_dirs; do
    mkdir -p "$d/policies/managed"
    cat > "$d/policies/managed/prayer-display.json" <<EOF
{"HomepageLocation":"$url","HomepageIsNewTabPage":false,"ShowHomeButton":true,
 "RestoreOnStartup":4,"RestoreOnStartupURLs":["$url"],"ManagedBookmarks":$bookmark}
EOF
  done
  # Firefox allows one policies file: never overwrite one we did not write.
  if [ ! -f "$ff" ] || grep -q '"Prayer Display"' "$ff"; then
    mkdir -p "${ff%/*}"
    cat > "$ff" <<EOF
{"policies":{"Homepage":{"URL":"$url","StartPage":"homepage"},"ManagedBookmarks":$bookmark}}
EOF
  else
    echo "Skipped Firefox: $ff already exists" >&2
  fi
}

# Slow links drop long downloads: keep the partial file and resume until it is complete.
download() {
  local url=$1 file=$2
  for _ in $(seq 100); do
    gzip -t "$file" 2>/dev/null && return
    curl -fL -# --connect-timeout 20 --speed-limit 1 --speed-time 30 -C - -o "$file" "$url" && continue
    echo "Download interrupted at $(stat -c %s "$file" 2>/dev/null || echo 0) bytes, resuming" >&2
    sleep 3
  done
  return 1
}

update() {
  local tag current url file
  step="asking GitHub for the latest version (check the internet connection)"
  tag=$(curl --retry 5 --retry-all-errors --connect-timeout 20 -fsSLo /dev/null -w '%{url_effective}' "https://github.com/$repo/releases/latest")
  tag=${tag##*/}
  current=$(cat "$dir/VERSION" 2>/dev/null || true)
  [ "$tag" = "$current" ] && { echo "Up to date ($tag)"; return; }

  echo "Updating ${current:-none} -> $tag"
  step="downloading $tag (run the same command again, it resumes)"
  file=$dir/$tag.tar.gz
  download "https://github.com/$repo/releases/download/$tag/prayer-display-$tag-linux-x64.tar.gz" "$file"
  step="unpacking $tag"
  # Extract under $dir, not /tmp, so files get the right SELinux label.
  rm -rf "$dir/app.new" && mkdir -p "$dir/app.new"
  tar -xzf "$file" --no-same-owner -C "$dir/app.new"
  rm -f "$dir"/*.tar.gz

  step="starting the app"
  rm -rf "$dir/app.old"
  [ -d "$dir/app" ] && mv "$dir/app" "$dir/app.old"
  mv "$dir/app.new" "$dir/app"
  systemctl restart prayer-display

  url=$(local_url)
  for _ in $(seq 90); do
    # Check the service too: another process on the port would also answer.
    if systemctl is-active --quiet prayer-display && curl -fs -o /dev/null "$url"; then
      echo "$tag" > "$dir/VERSION"
      echo "Running $tag"
      return
    fi
    sleep 1
  done

  echo "$tag failed to start, last log lines:" >&2
  journalctl -u prayer-display -n 30 --no-pager >&2 || true
  step="starting the app: $(journalctl -u prayer-display -n 200 --no-pager -o cat | grep -iE "unhandled exception|couldn't find|failed at step|address already" | tail -1 | cut -c1-200 || true)"
  if [ -d "$dir/app.old" ]; then
    rm -rf "$dir/app" && mv "$dir/app.old" "$dir/app"
    systemctl restart prayer-display
  fi
  return 1
}

show_paths() {
  local screen
  screen=$(curl -fsm 5 "$(local_url)" | sed -n 's/.*data-phase="\([^"]*\)".*/\1/p' || true)
  case "$screen" in
    Sleeping) screen="Sleeping (black on purpose: night sleep, turn it off in $(local_url)/admin/schedule)" ;;
    PrayerInProgress) screen="PrayerInProgress (black on purpose: ends 8 minutes after iqama)" ;;
  esac
  cat <<EOF

App:       $dir/app (version $(cat "$dir/VERSION" 2>/dev/null || echo "none, install failed"))
Database:  $state/prayer_display.db
Config:    $env_file
Service:   $units/prayer-display.service ($(systemctl is-active prayer-display || true))
Updater:   $self
URL:       $(local_url)
Screen:    ${screen:-no answer}
Logs:      sudo journalctl -u prayer-display -f
EOF
}

finish() {
  local code=$?
  show_paths
  [ $code = 0 ] || printf '\nFAILED while %s\n' "$step"
  exit $code
}

# Stop the service and any copy of the app started outside it.
stop_all() {
  local u pid name=PrayerDisplay.W  # the kernel cuts process names to 15 characters
  # One at a time: a single missing unit would make systemctl skip the others.
  for u in prayer-display-update.timer prayer-display.service; do
    systemctl stop "$u" 2>/dev/null || true
  done
  for pid in $(pgrep -x "$name" || true); do
    echo "Killing another copy (pid $pid): $(readlink "/proc/$pid/exe" || true)"
    kill "$pid" 2>/dev/null || true
  done
  for _ in $(seq 10); do pgrep -x "$name" >/dev/null || break; sleep 1; done
  pkill -9 -x "$name" || true
}

# Remove everything the installer created, database and password included. No backup.
delete_all() {
  local u d
  stop_all
  for u in prayer-display-update.timer prayer-display-update.service prayer-display.service; do
    systemctl disable "$u" 2>/dev/null || true
  done
  rm -rf "$dir" "$state" "${state%/*}/private/prayer-display" "$env_file" "$self" "$units"/prayer-display*
  rm -f /var/lib/systemd/timers/stamp-prayer-display-update.timer
  for d in $browser_dirs; do rm -f "$d/policies/managed/prayer-display.json"; done
  if grep -qs '"Prayer Display"' "$ff"; then rm -f "$ff"; fi
  systemctl daemon-reload
  echo "Prayer Display deleted: app, database, config, services, browser settings"
  # Made by earlier versions of this script; they may hold the only copy of the schedule.
  if ls -d /var/backups/prayer-display-* 2>/dev/null; then echo "Old backups above were kept, delete them by hand"; fi
}

# .NET aborts at startup without the ICU library (used for Arabic dates).
require_icu() {
  local libs
  libs=$(ldconfig -p)
  [[ $libs == *libicuuc.so* ]] && return
  if command -v dnf >/dev/null; then dnf install -y libicu
  else echo "Install the ICU library first (Debian/Ubuntu: apt install libicu-dev)" >&2; exit 1
  fi
}

install_all() {
  local port
  trap finish EXIT
  step="installing the ICU library"
  require_icu
  mkdir -p "$dir"

  if [ -f "$0" ]; then install -m 755 "$0" "$self"
  else
    step="downloading the update script"
    curl --retry 5 --retry-all-errors --connect-timeout 20 -fsSL "$raw_url" -o "$self"
    chmod 755 "$self"
  fi

  if [ ! -f "$env_file" ]; then
    install -m 600 /dev/null "$env_file"
    cat > "$env_file" <<EOF
AdminPassword=${ADMIN_PASSWORD:-imam}
ASPNETCORE_URLS=http://0.0.0.0:${PORT:-5000}
EOF
  fi

  # Never installed, or the last try failed: nothing else may hold the port.
  if [ ! -f "$dir/VERSION" ]; then
    stop_all
    port=$(local_url); port=${port##*:}
    step="checking port $port: another program uses it"
    if ss -ltnH "sport = :$port" | grep -q .; then ss -ltnp "sport = :$port"; exit 1; fi
  fi

  step="writing the service files"
  cat > /etc/systemd/system/prayer-display.service <<EOF
[Unit]
Description=Prayer Display
After=network.target

[Service]
DynamicUser=yes
StateDirectory=prayer-display
WorkingDirectory=$dir/app
EnvironmentFile=$env_file
Environment=ConnectionStrings__PrayerDisplay="Data Source=/var/lib/prayer-display/prayer_display.db"
ExecStart=$dir/app/PrayerDisplay.Web
Restart=always
RestartSec=5

[Install]
WantedBy=multi-user.target
EOF

  cat > /etc/systemd/system/prayer-display-update.service <<EOF
[Unit]
Description=Update Prayer Display
After=network-online.target
Wants=network-online.target

[Service]
Type=oneshot
ExecStart=$self
EOF

  # ponytail: fixed nightly slot; change with `systemctl edit prayer-display-update.timer` if it clashes with a prayer.
  cat > /etc/systemd/system/prayer-display-update.timer <<EOF
[Unit]
Description=Daily Prayer Display update

[Timer]
OnCalendar=*-*-* 01:30
Persistent=true

[Install]
WantedBy=timers.target
EOF

  browser_policies
  systemctl daemon-reload
  systemctl enable prayer-display prayer-display-update.timer
  systemctl start prayer-display-update.timer
  update
}

[ "$(id -u)" = 0 ] || { echo "Run as root" >&2; exit 1; }
case "${1:-}" in
  -d) delete_all ;;
  "") if [ "$(basename "$0")" = prayer-display-update ]; then trap finish EXIT; update; else install_all; fi ;;
  *) echo "Unknown option: $1 (only -d, delete everything)" >&2; exit 1 ;;
esac
