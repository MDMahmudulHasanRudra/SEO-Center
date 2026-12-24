# Backups and restore

A backup has two parts, and you need both:

- **The database** (`seo.dump`): projects, keywords, reports, users, everything you see in the app.
- **The keys folder** (`keys/`): the saved logins of Google, analytics and the other services. Without it, the saved keys cannot be read, and you have to enter them again on the Integrations page.

The backup script always makes both, puts them in one dated folder, and checks them.

```
backups/
  20261224-023000/
    seo.dump
    keys/
    README.txt
```

The script keeps the newest 14 backups. It deletes older ones only after the new one has been checked, and only folders inside `backups/`.

**Store backups off the server.** A backup contains your saved service keys. Keep copies on another computer or drive, and protect them like passwords (for example, a folder encrypted with BitLocker or VeraCrypt).

## Part 1: Make a backup on the server

Log in with SSH, go to the folder with the project, then run:

```sh
cd seo-center
sh scripts/backup.sh
```

**You should see:** a few lines ending with `Backup saved:` and a folder path. The whole thing takes less than a minute for a small database.

If you see `The database is not running`, start the app first: `docker compose -f docker-compose.prod.yml up -d`.

### Make it automatic every night

1. Open the scheduler:
   ```sh
   crontab -e
   ```
   Choose `nano` if asked.
2. Add this line at the end, with your real folder path (run `pwd` in the project folder to find it):
   ```
   30 2 * * * cd /home/YOUR-USER/seo-center && sh scripts/backup.sh >> backups/backup-log.txt 2>&1
   ```
3. Save and close.

**Check it the next morning:** `ls backups` shows a new folder from 02:30, and `tail backups/backup-log.txt` ends with `Backup saved:`.

### Copy the backups to your own computer

Run this on your own computer (not the server), with your real server address and user name:

```sh
scp -r YOUR-USER@YOUR-SERVER:seo-center/backups ./seo-backups
```

**You should see:** a folder `seo-backups` on your computer, with the dated folders in it. Do this at least once a week.

## Part 2: Make a backup on Windows (test or local copy)

If you run SEO Center on a Windows computer with Docker Desktop, open PowerShell in the project folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\backup.ps1
```

**You should see:** `Backup saved:` and a path under `backups\`.

## Part 3: Restore a backup

Restoring replaces **everything** in the database and the saved keys with what is in the backup. Anything you added after that backup is lost. The script makes a backup of the current data first, so you can undo a restore.

### On the server

1. Choose the backup folder, for example `backups/20261224-023000`. Run `ls backups` to see them.
2. Run:
   ```sh
   sh scripts/restore.sh backups/20261224-023000
   ```
3. The script shows what it will replace. Read it, then type `RESTORE` in capitals and press Enter. Anything else cancels, and nothing changes.
4. Wait. The script makes a safety backup, stops the app, restores the database and the keys, and starts the app again. This takes a few minutes.

**You should see** at the end: `Done. Open the site and check that your data is there.` and the name of the safety backup.

Then open the site, sign in, and check:
- Your projects and keywords are there.
- The Integrations page still shows your services as connected.

### On Windows

```powershell
powershell -ExecutionPolicy Bypass -File scripts\restore.ps1 -BackupFolder backups\20261224-023000
```

Then type `RESTORE` when asked. The same steps and results apply.

### If a restore goes wrong

The script stops at the first error and prints the name of the safety backup. To go back to it, run the restore command again with that folder. Do not delete any backup folder until you have checked the result.

## Part 4: Restore drill on a second machine

Do this at least once, before you need it, and then every three months. A backup you have never restored is not proven. Use a second computer or a spare server, not the live one.

What you need: a Linux server or computer with Docker (follow `docs/deployment.md` steps 3 and 4), and one backup folder copied from the live server.

1. **Start the stack once.** The restore needs the database and the app to have run at least once, so that the keys folder exists:
   ```sh
   cd seo-center
   cp .env.production.example .env
   nano .env
   ```
   Fill in `DOMAIN` (it can be a test name), `DB_PASSWORD` and `SEO_IMAGE` as in `docs/deployment.md`, step 5. Then:
   ```sh
   docker compose -f docker-compose.prod.yml up -d
   docker compose -f docker-compose.prod.yml ps
   ```
   **You should see:** `app` and `db` running, `app` `(healthy)`.
2. **Copy the backup folder in.** From your own computer:
   ```sh
   scp -r ./seo-backups/20261224-023000 YOUR-USER@DRILL-SERVER:seo-center/backups/
   ```
   On the drill machine, `ls backups` should show that folder.
3. **Check the backup folder by hand.** `ls backups/20261224-023000` should show `seo.dump`, `keys` and `README.txt`. `ls backups/20261224-023000/keys` should show files.
4. **Restore it:**
   ```sh
   sh scripts/restore.sh backups/20261224-023000
   ```
   Type `RESTORE`.
   **You should see:** `Done.` with no error lines.
5. **Check the result.** Open the drill site at `https://YOUR-DRILL-DOMAIN`. Sign in with an account from the live server, using its usual password. Check projects, keywords and that the Integrations page still shows saved services as connected.
6. **Write down the result:** the date, the backup folder used, and "pass" or what failed. Keep this note with the backup folder.

**If the drill fails**, do not run the drill on the live server to find out why. Send the note and the last lines of `docker compose -f docker-compose.prod.yml logs app` to whoever supports the project.

## Part 5: Check a backup without restoring it

The backup script already checks the dump when it is made. To look at one yourself, on a machine with Docker:

```sh
docker compose -f docker-compose.prod.yml cp backups/20261224-023000/seo.dump db:/tmp/check.dump
docker compose -f docker-compose.prod.yml exec -T db pg_restore --list /tmp/check.dump > /dev/null && echo "The dump is readable"
docker compose -f docker-compose.prod.yml exec -T db rm -f /tmp/check.dump
```

**You should see:** `The dump is readable`. Errors mean the file is damaged; use an older backup.

## Rules that keep backups safe

- Back up before every update (`docs/deployment.md`, "How to update").
- Never delete the `keys` folder of a backup. It is the only copy of the saved logins.
- Never run `docker compose ... down -v`. The `-v` deletes the database and the keys.
- Keep the copies off the server.
