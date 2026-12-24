#!/bin/sh
# Backs up the database and the keys folder together into backups/<date-time>/.
# Usage: sh scripts/backup.sh [compose-file]
# Without a file it picks docker-compose.prod.yml on a server (DOMAIN is set in .env) and docker-compose.yml on your own computer.
# Keeps the newest 14 backups. Old ones are deleted only after the new one is checked.
set -eu
# The backup holds everybody's data and the keys: only this user may read it.
umask 077
root=$(cd "$(dirname "$0")/.." && pwd)
cd "$root"
default=docker-compose.yml
grep -qE "^DOMAIN=.+" .env 2>/dev/null && default=docker-compose.prod.yml
compose_file=${1:-$default}
keep=14
[ -f "$compose_file" ] || { echo "Cannot find $compose_file in $root."; exit 1; }
dc() { docker compose -f "$compose_file" "$@"; }

[ -n "$(dc ps -q db)" ] || { echo "The database is not running. Start it with: docker compose -f $compose_file up -d"; exit 1; }

if command -v sha256sum >/dev/null 2>&1; then hash() { sha256sum "$1" | cut -d' ' -f1; }
else hash() { shasum -a 256 "$1" | cut -d' ' -f1; }; fi

stamp=$(date +%Y%m%d-%H%M%S)
backups="$root/backups"
work="$backups/$stamp.partial"
final="$backups/$stamp"
dump="seo-$stamp.dump"
mkdir -p "$backups"
mkdir "$work"
trap 'rm -rf "$work"' EXIT INT TERM

# 1. Dump inside the database container, check it can be read, and copy it out.
dc exec -T db pg_dump -U seo -Fc -f "/tmp/$dump" seo
dc exec -T db pg_restore --list "/tmp/$dump" > /dev/null
remote=$(dc exec -T db sha256sum "/tmp/$dump" | cut -d' ' -f1)
dc cp "db:/tmp/$dump" "$work/seo.dump"
dc exec -T db rm -f "/tmp/$dump"

# 2. The keys folder. Saved logins cannot be read without it.
dc cp app:/keys "$work/keys"
[ -n "$(find "$work/keys" -type f | head -n 1)" ] || { echo "The keys folder is empty. Backup stopped."; exit 1; }

# 3. Check the copies: the same file, and the dump can still be listed.
[ "$(hash "$work/seo.dump")" = "$remote" ] || { echo "The copied dump does not match the original. Backup stopped."; exit 1; }
printf 'Backup made %s.\nseo.dump = PostgreSQL database. keys/ = saved service keys. Restore with scripts/restore.sh or scripts/restore.ps1.\n' "$stamp" > "$work/README.txt"

# 4. Only now give the backup its final name, then remove old backups.
mv "$work" "$final"
trap - EXIT INT TERM
ls -1d "$backups"/[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9][0-9][0-9] 2>/dev/null | sort -r | tail -n +$((keep + 1)) | while IFS= read -r old; do
  case "$old" in "$backups"/*) rm -rf -- "$old" ;; esac
done
echo "Backup saved: $final"
