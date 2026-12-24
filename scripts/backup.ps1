# Backs up the database and the keys folder together into backups\<date-time>\.
# Usage (Windows PowerShell 5.1, from the project folder):
#   powershell -ExecutionPolicy Bypass -File scripts\backup.ps1
# It picks docker-compose.prod.yml on a server (DOMAIN is set in .env) and docker-compose.yml on your own computer.
# Keeps the newest 14 backups. Old ones are deleted only after the new one is checked.
param([string]$ComposeFile)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
$keep = 14
if (-not $ComposeFile) {
    # A server has DOMAIN in .env; your own computer does not.
    $onServer = (Test-Path -LiteralPath '.env') -and (Select-String -LiteralPath '.env' -Pattern '^DOMAIN=.+' -Quiet)
    $ComposeFile = if ($onServer) { 'docker-compose.prod.yml' } else { 'docker-compose.yml' }
}
if (-not (Test-Path -LiteralPath $ComposeFile)) { throw "Cannot find $ComposeFile in $root." }

$dbId = & docker compose -f $ComposeFile ps -q db
if (-not $dbId) { throw "The database is not running. Start it with: docker compose -f $ComposeFile up -d" }

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backups = [System.IO.Path]::GetFullPath((Join-Path $root 'backups'))
$work = Join-Path $backups "$stamp.partial"
$final = Join-Path $backups $stamp
$dump = "seo-$stamp.dump"
New-Item -ItemType Directory -Force -Path $backups | Out-Null
New-Item -ItemType Directory -Path $work | Out-Null

try {
    # 1. Dump inside the database container, check it can be read, and copy it out.
    & docker compose -f $ComposeFile exec -T db pg_dump -U seo -Fc -f "/tmp/$dump"
    if ($LASTEXITCODE -ne 0) { throw 'pg_dump failed.' }
    & docker compose -f $ComposeFile exec -T db pg_restore --list "/tmp/$dump" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'The dump cannot be read (pg_restore --list failed).' }
    $remote = ((& docker compose -f $ComposeFile exec -T db sha256sum "/tmp/$dump") -split ' ')[0]
    & docker compose -f $ComposeFile cp "db:/tmp/$dump" (Join-Path $work 'seo.dump')
    if ($LASTEXITCODE -ne 0) { throw 'Copying the dump out of the container failed.' }
    & docker compose -f $ComposeFile exec -T db rm -f "/tmp/$dump" | Out-Null

    # 2. The keys folder. Saved logins cannot be read without it.
    & docker compose -f $ComposeFile cp app:/keys (Join-Path $work 'keys')
    if ($LASTEXITCODE -ne 0) { throw 'Copying the keys folder failed.' }
    if (-not (Get-ChildItem -LiteralPath (Join-Path $work 'keys') -File -Recurse | Select-Object -First 1)) {
        throw 'The keys folder is empty. Backup stopped.'
    }

    # 3. Check the copy: same bytes as in the container.
    $local = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $work 'seo.dump')).Hash
    if ($local.ToLower() -ne $remote.ToLower()) { throw 'The copied dump does not match the original. Backup stopped.' }
    Set-Content -LiteralPath (Join-Path $work 'README.txt') -Encoding utf8 -Value "Backup made $stamp.`r`nseo.dump = PostgreSQL database. keys\ = saved service keys. Restore with scripts\restore.ps1 or scripts/restore.sh."

    # 4. Only now give the backup its final name, then remove old backups inside the backups folder.
    Rename-Item -LiteralPath $work -NewName $stamp
} catch {
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
    throw
}

Get-ChildItem -LiteralPath $backups -Directory |
    Where-Object { $_.Name -match '^\d{8}-\d{6}$' } |
    Sort-Object Name -Descending |
    Select-Object -Skip $keep |
    ForEach-Object {
        if ($_.FullName.StartsWith($backups + [System.IO.Path]::DirectorySeparatorChar)) {
            Remove-Item -LiteralPath $_.FullName -Recurse -Force
        }
    }
Write-Host "Backup saved: $final"
