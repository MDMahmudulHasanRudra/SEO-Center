# Put SEO Center on a server

This guide is for a small Linux server (Ubuntu 24.04 or Debian 12) and a domain name, such as `seo.example.com`.
You copy and paste commands into a terminal. Each step says what you should see. If you see something else, stop and read the "If something is wrong" part at the end.

You need:
- A server with at least 2 GB of memory and 20 GB of free disk space. 4 GB is better.
- A domain name you control, and access to its DNS settings.
- Someone who can log in to the server with SSH. Ask whoever set it up if you are not sure.

Commands below are for the server, after you have logged in with SSH. Replace `seo.example.com` with your domain everywhere.

## 1. Point the domain at the server

1. In your domain's DNS settings, add an `A` record: name `seo` (or `@` for the bare domain), value = the server's public IP address.
2. Wait a few minutes. On the server, run:
   ```sh
   getent hosts seo.example.com
   ```
   **You should see:** the server's IP address. If you see nothing, wait longer and try again. The certificate step below fails until this works.

## 2. Open the right doors in the firewall

```sh
sudo ufw allow OpenSSH
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw enable
```

**You should see:** `Firewall is active`. Only SSH, 80 and 443 are open. The app and the database are not reachable from the internet, even though Docker is installed.

## 3. Install Docker

Follow the official guide for your system: https://docs.docker.com/engine/install/ (choose Ubuntu or Debian, then "Install using the apt repository"). Then add your user to the `docker` group, log out, and log in again:

```sh
sudo usermod -aG docker $USER
```

Check it:

```sh
docker compose version
```

**You should see:** a line such as `Docker Compose version v2.x`.

## 4. Get the SEO Center files

```sh
git clone <the repository address> seo-center
cd seo-center
```

Use the repository address from whoever gives you the project. **You should see:** a folder `seo-center` containing `docker-compose.prod.yml`.

## 5. Write your settings

1. Copy the example settings file:
   ```sh
   cp .env.production.example .env
   ```
2. Make a database password. Run this and copy the long line it prints:
   ```sh
   openssl rand -hex 24
   ```
   Keep a copy in your password manager. You will not need to type it again.
3. Open the settings file:
   ```sh
   nano .env
   ```
   Fill in the three lines:
   - `DOMAIN=seo.example.com` (your domain)
   - `DB_PASSWORD=` followed by the password from step 2
   - `SEO_IMAGE=` followed by the version to run, for example `ghcr.io/your-github-name/seo-center:1.0.0`. The version numbers are on the Releases page of the repository.

   No version published yet? Build the image on the server instead. This needs 4 GB of memory and about ten minutes:
   ```sh
   docker build -t seo-center:local .
   ```
   Then write `SEO_IMAGE=seo-center:local`. To update later: `git pull`, the same build command, and step 6 again.

   Save with `Ctrl+O`, Enter, then close with `Ctrl+X`.

**Do not** put quotation marks or spaces around the values.

## 6. Start it

```sh
docker compose -f docker-compose.prod.yml up -d
```

The first start downloads the images and takes a few minutes. Then check:

```sh
docker compose -f docker-compose.prod.yml ps
```

**You should see:** three lines, `app`, `db` and `caddy`, with `running` in the status. `app` shows `(healthy)` after about a minute. If `app` says `starting` for longer, wait another minute.

## 7. Open the site

Open `https://seo.example.com` in your browser.

**You should see:** the sign-in page with a padlock in the address bar. Click "Sign up". The first account becomes the administrator. Everyone else joins by invitation.

If the padlock is missing or the browser shows a certificate warning, check the `caddy` log:

```sh
docker compose -f docker-compose.prod.yml logs caddy --tail 50
```

**You should see**, near the end, a line that mentions `certificate obtained`. If it says a challenge failed, step 1 (DNS) or step 2 (ports 80 and 443) is wrong.

## 8. Make backups every day

Read `docs/backup-restore.md`. In short: run this once to check it works, then schedule it.

```sh
sh scripts/backup.sh
```

**You should see:** `Backup saved:` followed by a folder name under `backups/`.

Then copy the backups to another computer regularly. A backup that lives only on the server is lost if the server is lost.

## How to update to a new version

1. Look up the new version number on the Releases page of the repository, for example `1.1.0`.
2. Make a backup first:
   ```sh
   sh scripts/backup.sh
   ```
3. Open `.env` with `nano .env` and change the end of the `SEO_IMAGE` line to the new version. For example `ghcr.io/your-github-name/seo-center:1.1.0`.
4. Download the new image and restart:
   ```sh
   docker compose -f docker-compose.prod.yml pull app
   docker compose -f docker-compose.prod.yml up -d
   ```
5. Check with `docker compose -f docker-compose.prod.yml ps` (`app` should show `(healthy)`), then open the site.

## How to go back to the old version

Change `SEO_IMAGE` in `.env` back to the old version number, then run `docker compose -f docker-compose.prod.yml up -d` again.

**Important:** a new version can change the database. Going back to an old app version does not undo those changes. If the new version caused problems with your data, put back the backup you made in step 2 of the update, as described in `docs/backup-restore.md`.

## How to stop and start

```sh
docker compose -f docker-compose.prod.yml stop     # pause everything; data is kept
docker compose -f docker-compose.prod.yml start    # start again
docker compose -f docker-compose.prod.yml down     # stop and remove the containers; data is kept
```

**Never** add `-v` to these commands. `-v` deletes the database and the saved keys.

## Using your own proxy instead of Caddy

The app believes the visitor's address and `https` only from the proxies listed in `TrustedProxies` (set for you in `docker-compose.prod.yml`). If you put it behind another proxy, such as Nginx or a load balancer, set `TrustedProxies` to that proxy's address. Without it, all visitors look like one person and share one sign-in limit. See `docs/security.md`.

## Using the published image on another machine

Each release is published as an image on GitHub Container Registry, for example `ghcr.io/your-github-name/seo-center:1.0.0`. To run it on another computer, use the same `docker-compose.prod.yml` and `.env` files there. The image holds the app; the compose file also starts the database and the web proxy.

If `docker pull` says "denied", the package is private. Its owner must make it public on the package page of GitHub, or you must log in to `ghcr.io` with a GitHub access token that can read packages. Do not share that token in chat or email.

## Reset a forgotten administrator password

```sh
docker compose -f docker-compose.prod.yml exec app dotnet Seo.Api.dll reset-password you@example.com "a new long password"
```

**You should see:** a short confirmation. Use the exact email address of the account.

## If something is wrong

| What you see | What to do |
| --- | --- |
| `The variable DOMAIN is missing a value` (or `DB_PASSWORD`, `SEO_IMAGE`) | Step 5: `.env` is missing or a line is empty. |
| `caddy` log says a challenge failed | Step 1 (DNS must point here) and step 2 (ports 80 and 443 must be open). |
| `app` stays `unhealthy` | Run `docker compose -f docker-compose.prod.yml logs app --tail 100` and send the last lines to whoever supports the project. |
| The site shows an error page | Check `logs app` as above. Do not restart the database while the app is starting. |

To see all logs at once, run `docker compose -f docker-compose.prod.yml logs --tail 50`.
