# Puts a backup back: the database and the keys folder. Stops the app while it works.
# Usage (Windows PowerShell 5.1, from the project folder):
#   powershell -ExecutionPolicy Bypass -File scripts\restore.ps1 -BackupFolder backups\20261224-101500
# First it makes a new backup of what is there now, so you can undo this.
param(
    [Parameter(Mandatory = $true)][string]$BackupFolder,
    [string]$ComposeFile
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
if (-not $ComposeFile) {
    # A server has DOMAIN in .env; your own computer does not.
    $onServer = (Test-Path -LiteralPath '.env') -and (Select-String -LiteralPath '.env' -Pattern '^DOMAIN=.+' -Quiet)
    $ComposeFile = if ($onServer) { 'docker-compose.prod.yml' } else { 'docker-compose.yml' }
}
if (-not (Test-Path -LiteralPath $ComposeFile)) { throw "Cannot find $ComposeFile in $root." }
$folder = (Resolve-Path -LiteralPath $BackupFolder).Path
$dumpFile = Join-Path $folder 'seo.dump'
$keysDir = Join-Path $folder 'keys'
if (-not ((Test-Path -LiteralPath $dumpFile) -and (Test-Path -LiteralPath $keysDir -PathType Container))) {
    throw "$folder is not a complete backup (it needs seo.dump and keys\)."
}

Write-Host 'This replaces the database and the saved keys with the copy in:'
Write-Host "  $folder"
Write-Host 'Everything saved since then will be lost (a backup of it is made first).'
$typed = Read-Host 'Type RESTORE (capitals) to continue, or anything else to cancel'
if ($typed -cne 'RESTORE') { Write-Host 'Cancelled. Nothing was changed.'; return }

Write-Host 'Making a backup of the current data first...'
& (Join-Path $PSScriptRoot 'backup.ps1') -ComposeFile $ComposeFile
$safety = Get-ChildItem -LiteralPath (Join-Path $root 'backups') -Directory |
    Where-Object { $_.Name -match '^\d{8}-\d{6}$' } | Sort-Object Name -Descending | Select-Object -First 1

# Check the dump inside the database container before stopping anything.
& docker compose -f $ComposeFile up -d db
if ($LASTEXITCODE -ne 0) { throw 'Could not start the database.' }
& docker compose -f $ComposeFile cp $dumpFile 'db:/tmp/restore.dump'
if ($LASTEXITCODE -ne 0) { throw 'Could not copy the dump into the database container.' }
& docker compose -f $ComposeFile exec -T db pg_restore --list /tmp/restore.dump | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'seo.dump cannot be read. Nothing was changed.' }

Write-Host 'Stopping the app...'
& docker compose -f $ComposeFile stop app
& docker compose -f $ComposeFile exec -T db dropdb -U seo --if-exists --force seo
if ($LASTEXITCODE -ne 0) { throw 'Could not remove the old database.' }
& docker compose -f $ComposeFile exec -T db createdb -U seo seo
if ($LASTEXITCODE -ne 0) { throw 'Could not create the new database.' }
& docker compose -f $ComposeFile exec -T db pg_restore --no-owner --no-privileges -U seo -d seo /tmp/restore.dump
$restoreExit = $LASTEXITCODE
& docker compose -f $ComposeFile exec -T db rm -f /tmp/restore.dump | Out-Null
if ($restoreExit -ne 0) { throw "The database restore failed. Your data from before is in: $($safety.FullName)" }

# Replace the keys. The app runs as user app, so the copied files get its owner back.
& docker compose -f $ComposeFile run --rm --no-deps --user root --entrypoint sh app -c 'rm -rf /keys/* /keys/.[!.]* 2>/dev/null; true'
if ($LASTEXITCODE -ne 0) { throw 'Could not clear the old keys folder.' }
& docker compose -f $ComposeFile cp "$keysDir\." app:/keys
if ($LASTEXITCODE -ne 0) { throw 'Could not copy the keys folder back.' }
& docker compose -f $ComposeFile run --rm --no-deps --user root --entrypoint sh app -c 'chown -R app:app /keys && chmod -R go= /keys'
if ($LASTEXITCODE -ne 0) { throw 'Could not fix the owner of the keys folder.' }

Write-Host 'Starting the app...'
& docker compose -f $ComposeFile up -d
Write-Host 'Done. Open the site and check that your data is there.'
Write-Host "If something is wrong, restore the backup made just before this one: $($safety.FullName)"
