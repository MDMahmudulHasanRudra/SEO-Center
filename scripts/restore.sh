#!/bin/sh
# Puts a backup back: the database and the keys folder. Stops the app while it works.
# Usage: sh scripts/restore.sh backups/<date-time> [compose-file]
# First it makes a new backup of what is there now, so you can undo this.
set -eu
root=$(cd "$(dirname "$0")/.." && pwd)
cd "$root"
[ $# -ge 1 ] || { echo "Usage: sh scripts/restore.sh backups/<date-time> [compose-file]"; exit 1; }
folder=$(cd "$1" && pwd)
default=docker-compose.yml
grep -qE "^DOMAIN=.+" .env 2>/dev/null && default=docker-compose.prod.yml
compose_file=${2:-$default}
[ -f "$folder/seo.dump" ] && [ -d "$folder/keys" ] || { echo "$folder is not a complete backup (it needs seo.dump and keys/)."; exit 1; }
[ -f "$compose_file" ] || { echo "Cannot find $compose_file in $root."; exit 1; }
dc() { docker compose -f "$compose_file" "$@"; }

echo "This replaces the database and the saved keys with the copy in:"
echo "  $folder"
echo "Everything saved since then will be lost (a backup of it is made first)."
printf 'Type RESTORE (capitals) to continue, or anything else to cancel: '
read -r typed
[ "$typed" = "RESTORE" ] || { echo "Cancelled. Nothing was changed."; exit 0; }

echo "Making a backup of the current data first..."
sh "$root/scripts/backup.sh" "$compose_file"
safety=$(ls -1d "$root"/backups/[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9][0-9][0-9] | sort -r | head -n 1)

# Check the dump inside the database container before stopping anything.
dc up -d db
dc cp "$folder/seo.dump" db:/tmp/restore.dump
dc exec -T db pg_restore --list /tmp/restore.dump > /dev/null || { echo "seo.dump is not readable. Nothing was changed."; exit 1; }

echo "Stopping the app..."
dc stop app
dc exec -T db dropdb -U seo --if-exists --force seo
dc exec -T db createdb -U seo seo
if ! dc exec -T db pg_restore --no-owner --no-privileges -U seo -d seo /tmp/restore.dump; then
  dc exec -T db rm -f /tmp/restore.dump
  echo "The database restore failed. Your data from before is in: $safety"; exit 1
fi
dc exec -T db rm -f /tmp/restore.dump

# Replace the keys. The app runs as user app, so the copied files get its owner back.
dc run --rm --no-deps --user root --entrypoint sh app -c 'rm -rf /keys/* /keys/.[!.]* 2>/dev/null; true'
dc cp "$folder/keys/." app:/keys
dc run --rm --no-deps --user root --entrypoint sh app -c 'chown -R app:app /keys && chmod -R go= /keys'

echo "Starting the app..."
dc up -d
echo "Done. Open the site and check that your data is there."
echo "If something is wrong, restore the backup made just before this one: $safety"
