#!/bin/bash
# Puts seo.chithii.com on nginx with its own certificate. Run ONCE on the live server, as:
#   sudo bash ~/seo-center/deploy/install-nginx.sh <the owner's IP address>
# Touches only sites-enabled/seo.conf, snippets/seo-first-signup.conf and the certificate "seo.chithii.com".
# `nginx -t` runs before every reload, and a failed step removes the site again.
set -u
NAME=seo.chithii.com
SITE=/etc/nginx/sites-enabled/seo.conf
LOCK=/etc/nginx/snippets/seo-first-signup.conf
FULL="$(dirname "$0")/nginx-seo.conf"
OWNER="${1:-}"

[ "$(id -u)" = 0 ] || { echo "Run it with sudo."; exit 1; }
[ -f "$FULL" ] || { echo "Missing $FULL"; exit 1; }
[[ "$OWNER" =~ ^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "Give the IP address that may create the first account."; exit 1; }
[ ! -e "$SITE" ] || { echo "$SITE already exists. Nothing changed."; exit 1; }
undo() { echo "FAILED: $1 - removing $SITE"; rm -f "$SITE"; nginx -t -q && systemctl reload nginx; exit 1; }

printf '# Only this address may create the first account. Empty this file once it exists.\nallow %s;\ndeny all;\n' "$OWNER" > "$LOCK"

# 1. Port 80 only (the certificate's web check needs it), until the certificate exists.
if [ ! -e "/etc/letsencrypt/live/$NAME/fullchain.pem" ]; then
  awk 'BEGIN{n=0} /^server \{/{n++} n==1' "$FULL" > "$SITE"
  nginx -t -q || undo "nginx test (port 80)"
  systemctl reload nginx
  certbot certonly --webroot -w /var/www/certbot -d "$NAME" --cert-name "$NAME" --non-interactive --agree-tos \
    || undo "certificate"
fi

# 2. The full site.
cp "$FULL" "$SITE"
nginx -t -q || undo "nginx test (full)"
systemctl reload nginx
echo "OK: https://$NAME is served by nginx. Sign-up is open only to $OWNER."
