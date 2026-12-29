#!/usr/bin/env bash
# Sets up the EHR relay on a small Debian or Ubuntu server in Georgia. Run as root:
#
#   bash ehr-relay.sh <allowed-ip> [<allowed-ip> ...]
#
# Pass every outbound IP of the Azure Web App. The relay forwards raw TCP on port 443 to the EHR
# service and nothing else. TLS runs from the API to the ministry, so the relay cannot read
# the traffic. Only failed and refused connections are logged (address and time, no content).
set -euo pipefail

TARGET=ehrsvc.moh.gov.ge:443

[ "$(id -u)" = 0 ] || { echo "Run as root" >&2; exit 1; }
# Azure shows the addresses separated by commas, so accept that form too.
set -- $(echo "$*" | tr ',' ' ')
[ $# -gt 0 ] || { echo "Usage: $0 <allowed-ip> [<allowed-ip> ...]" >&2; exit 1; }
for ip in "$@"; do
  octet='(25[0-5]|2[0-4][0-9]|1?[0-9]?[0-9])'
  [[ $ip =~ ^($octet\.){3}$octet$ ]] || { echo "Not an IPv4 address: $ip" >&2; exit 1; }
done

if ! timeout 15 bash -c "exec 3<>/dev/tcp/${TARGET/://}"; then
  echo "This server cannot reach $TARGET, so it cannot be used as the relay" >&2
  exit 1
fi

export DEBIAN_FRONTEND=noninteractive
apt-get update -q
apt-get install -yq nginx-light libnginx-mod-stream unattended-upgrades cron
printf 'APT::Periodic::Update-Package-Lists "1";\nAPT::Periodic::Unattended-Upgrade "1";\n' \
  > /etc/apt/apt.conf.d/20auto-upgrades

{
  cat <<'CONF'
user www-data;
pid /run/nginx.pid;
include /etc/nginx/modules-enabled/*.conf;
error_log /var/log/nginx/error.log error;
events {}
stream {
    access_log off;
    server {
        listen 443;
CONF
  printf '        allow %s;\n' "$@"
  cat <<CONF
        deny all;
        proxy_connect_timeout 15s;
        proxy_timeout 90s;
        proxy_pass $TARGET;
    }
}
CONF
} > /etc/nginx/nginx.conf.new
nginx -t -c /etc/nginx/nginx.conf.new
mv /etc/nginx/nginx.conf.new /etc/nginx/nginx.conf

# nginx resolves the target only when it loads, so reload daily in case the ministry moves it.
echo '17 4 * * * root systemctl reload-or-restart nginx' > /etc/cron.d/ehr-relay

# nginx refuses to start while DNS is not answering, for example early in a reboot. Keep trying.
mkdir -p /etc/systemd/system/nginx.service.d
printf '[Unit]\nStartLimitIntervalSec=0\n[Service]\nRestart=on-failure\nRestartSec=30\n' \
  > /etc/systemd/system/nginx.service.d/restart.conf
systemctl daemon-reload

systemctl enable nginx
systemctl restart nginx
echo "Relay is ready. Allowed: $*"
