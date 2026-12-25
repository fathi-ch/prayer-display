#!/usr/bin/env bash
# Install Prayer Display as a systemd service that starts on boot, restarts on crash,
# updates itself daily from the latest GitHub release, and sets the display URL as
# home page, startup page and bookmark in Chrome, Chromium, Brave, Edge and Firefox.
#
# Install (as root):
#   curl -fsSL https://raw.githubusercontent.com/fathi-ch/prayer-display/main/scripts/install.sh \
#     | sudo ADMIN_PASSWORD='secret' bash
# Update now:   sudo prayer-display-update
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
    | tar -xz -C "$dir/app.new"

  rm -rf "$dir/app.old"
  [ -d "$dir/app" ] && mv "$dir/app" "$dir/app.old"
  mv "$dir/app.new" "$dir/app"
  systemctl restart prayer-display

  url=$(local_url)
  for _ in $(seq 30); do
    if curl -fs -o /dev/null "$url"; then
      echo "$tag" > "$dir/VERSION"
      echo "Running $tag"
      return
    fi
    sleep 1
  done

  echo "$tag failed to start, rolling back" >&2
  if [ -d "$dir/app.old" ]; then
    rm -rf "$dir/app" && mv "$dir/app.old" "$dir/app"
    systemctl restart prayer-display
  fi
  return 1
}

install_all() {
  [ "$(id -u)" = 0 ] || { echo "Run as root" >&2; exit 1; }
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
  update
}

if [ "$(basename "$0")" = prayer-display-update ]; then update; else install_all; fi
