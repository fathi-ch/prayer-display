#!/usr/bin/env bash
# Install Prayer Display as a systemd service that starts on boot, restarts on crash,
# updates itself daily from the latest GitHub release, and sets the display URL as
# home page, startup page and bookmark in Chrome, Chromium, Brave, Edge and Firefox.
#
# Install (as root):
#   curl -fsSL https://raw.githubusercontent.com/fathi-ch/prayer-display/main/scripts/install.sh \
#     | sudo ADMIN_PASSWORD='secret' bash
# Update now:   sudo prayer-display-update
# Clean reinstall (backs up, then deletes app, database, config and units):
#   curl -fsSL https://raw.githubusercontent.com/fathi-ch/prayer-display/main/scripts/install.sh \
#     | sudo ADMIN_PASSWORD='secret' bash -s -- --reset
#
# Layout:
#   /opt/prayer-display/app          current release (replaced on update)
#   /var/lib/prayer-display          SQLite database (never touched by updates)
#   /etc/prayer-display.env          password, listen URL (never touched by updates)
set -euo pipefail

repo=fathi-ch/prayer-display
dir=/opt/prayer-display
env_file=/etc/prayer-display.env
self=/usr/local/bin/prayer-display-update

state=/var/lib/prayer-display
units=/etc/systemd/system
backups=/var/backups

local_url() { sed -n 's/^ASPNETCORE_URLS=//p' "$env_file" | sed 's/0\.0\.0\.0\|\*\|+/localhost/'; }

# Home page, startup page and a bookmark in every browser, via system policies.
browser_policies() {
  local url bookmark d ff=/etc/firefox/policies/policies.json
  url=$(local_url)
  bookmark="[{\"toplevel_name\":\"Prayer Display\"},{\"name\":\"Prayer Display\",\"url\":\"$url\"}]"
  for d in /etc/opt/chrome /etc/chromium /etc/brave /etc/opt/edge; do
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

update() {
  local tag current url
  tag=$(curl -fsSLo /dev/null -w '%{url_effective}' "https://github.com/$repo/releases/latest")
  tag=${tag##*/}
  current=$(cat "$dir/VERSION" 2>/dev/null || true)
  [ "$tag" = "$current" ] && { echo "Up to date ($tag)"; return; }

  echo "Updating ${current:-none} -> $tag"
  # Extract under $dir, not /tmp, so files get the right SELinux label.
  rm -rf "$dir/app.new" && mkdir -p "$dir/app.new"
  curl -fsSL "https://github.com/$repo/releases/download/$tag/prayer-display-$tag-linux-x64.tar.gz" \
    | tar -xz --no-same-owner -C "$dir/app.new"

  rm -rf "$dir/app.old"
  [ -d "$dir/app" ] && mv "$dir/app" "$dir/app.old"
  mv "$dir/app.new" "$dir/app"
  systemctl restart prayer-display

  url=$(local_url)
  for _ in $(seq 30); do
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
  echo "Rolling back" >&2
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

# Kill copies of the app started outside the service, then make sure the port is free.
kill_strays() {
  local pid port=${PORT:-5000} name=PrayerDisplay.W  # the kernel cuts process names to 15 characters
  for pid in $(pgrep -x "$name" || true); do
    echo "Killing another copy (pid $pid): $(readlink "/proc/$pid/exe" || true)"
    kill "$pid" 2>/dev/null || true
  done
  for _ in $(seq 10); do pgrep -x "$name" >/dev/null || break; sleep 1; done
  pkill -9 -x "$name" || true
  if ss -ltnH "sport = :$port" | grep -q .; then
    echo "Port $port is used by another program. Nothing was deleted. Stop it, or set PORT:" >&2
    ss -ltnp "sport = :$port" >&2
    exit 1
  fi
}

# Back up database and config, then delete everything the installer created.
reset_all() {
  local backup f u
  : "${ADMIN_PASSWORD:?Set ADMIN_PASSWORD, --reset deletes the current one}"
  # One at a time: a single missing unit would make systemctl skip the others.
  for u in prayer-display-update.timer prayer-display-update.service prayer-display.service; do
    systemctl stop "$u" 2>/dev/null || true
    systemctl disable "$u" 2>/dev/null || true
  done
  kill_strays

  backup=$backups/prayer-display-$(date +%Y%m%d-%H%M%S)
  mkdir -p "$backups" && mkdir -m 700 "$backup"
  # -L: with DynamicUser, $state is a symlink into /var/lib/private.
  if [ -e "$state" ]; then cp -aL "$state" "$backup/data"; fi
  for f in "$env_file" "$units"/prayer-display*; do
    if [ -e "$f" ]; then cp -a "$f" "$backup/"; fi
  done
  echo "Backup: $backup"

  rm -rf "$dir" "$state" "${state%/*}/private/prayer-display" "$env_file" "$self" "$units"/prayer-display*
  systemctl daemon-reload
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
  [ "$(id -u)" = 0 ] || { echo "Run as root" >&2; exit 1; }
  require_icu
  case "${1:-}" in
    "") ;;
    --reset) reset_all ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
  mkdir -p "$dir"

  if [ -f "$0" ]; then install -m 755 "$0" "$self"
  else curl -fsSL "https://raw.githubusercontent.com/$repo/main/scripts/install.sh" -o "$self" && chmod 755 "$self"
  fi

  if [ ! -f "$env_file" ]; then
    : "${ADMIN_PASSWORD:?Set ADMIN_PASSWORD for the first install}"
    install -m 600 /dev/null "$env_file"
    cat > "$env_file" <<EOF
AdminPassword=$ADMIN_PASSWORD
ASPNETCORE_URLS=http://0.0.0.0:${PORT:-5000}
EOF
  fi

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
  trap show_paths EXIT  # also on failure
  update
}

if [ "$(basename "$0")" = prayer-display-update ]; then update; else install_all "$@"; fi
