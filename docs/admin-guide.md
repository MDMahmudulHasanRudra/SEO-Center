# Administrator guide

SEO Center runs on one server. Whoever installed it runs it: keeps it up, keeps the keys and backups, adds people, and fixes problems. This guide is for that person. It assumes you can open a terminal in the folder with `docker-compose.yml`. For the first install, see the root `README.md` and [deployment.md](deployment.md).

Read [backup-restore.md](backup-restore.md) before you need it.

## Users and roles

| Role | Can do | Cannot do |
| --- | --- | --- |
| Owner | Everything an administrator can, plus hand ownership to someone else (`organization/transferOwnership`), which makes the old owner an administrator | Be removed or changed by an administrator. The owner's role can only be moved by transferring ownership |
| Administrator | Create, change and delete projects; change connections on the Integrations page; invite, change and remove people; change the organization's name | Hand over ownership |
| Member | Use every feature in the projects they were given | Create or delete projects, change connections, invite people |

Notes:

- Roles are per organization. The first account on a new install gets its own organization and is its owner.
- When you invite someone, choose the role: **Admin** (every project, can invite; selected first) or **Member** (only the projects you pick). A member with no project picked cannot be invited.
- An invitation is emailed when the Email card is connected. Otherwise, or when the mail server refuses it, the app gives you a link to pass on yourself. The link lasts 7 days. At most 20 invitations can wait at once, and 50 can be made per day for each organization.
- Inviting an address that already has a pending invitation replaces the old one.
- Removing a member, changing a role or changing projects takes effect on their next request.

## Connections (Integrations page)

Connections are the keys to outside services: Google, the AI helper, DataForSEO, email, alert channels and the rest. Every card in the app shows what it unlocks, its cost, and the steps to get its key. [integrations.md](integrations.md) has every one in detail.

- Every team connects its own services: an owner or administrator changes their own team's keys, and no team sees or spends another's. Sign in with Google and outgoing email are one for the whole server, and only the team that runs it can change those.
- **Customers**, near the bottom of the page, is only there for the team that runs the server. **Let anyone create an account** opens sign-up: each new person gets a team of their own, empty and without any of your keys. It also shows how many customer teams there are.
- **Quick connect** at the top takes any key, or Google's `client_secret` JSON file, and finds the right card by itself. **Set up everything free** goes through the free services one by one.
- On a card, press **Connect** (or Save) with the key. The app tests the key first and saves it only if the test passes, unless you choose to save anyway, for example while the service is down.
- Each card shows its last checks. Every 6 hours the app tests every connected service again. A service that stops working is written to the log once.
- A saved key works at once, with no restart, and it overrides the same setting in `.env`.
- A key written in `.env` shows as "from file". The page cannot change it, only replace it. **Remove** switches a `.env` value off as well.
- **Remove** deletes the saved values and its check history.
- Saved keys are encrypted in the database. The key that opens them is a file in the key folder (`/keys` in Docker, a volume called `seo_keys`). **Back up the key folder with the database.** Without it, the saved keys are unreadable and the card says "The saved value can no longer be read. Enter it again."

## Spend

The **Data spend** page (in Settings) shows what the paid services charged over the last 30 days, by feature and by project. It reads the `provider_costs` table, which is filled each time a paid lookup runs. Only owners and administrators see it, because it names the projects.

The app has no plans, payments or invoices. Each data provider bills the account whose key you connected. Check the bill at that provider too.

## Health

**System health**, at the bottom of the Integrations page, shows administrators the version, the size of the database, the free disk space, what failed in the last 7 days and when each scheduled task last ran. **Try again** starts a failed item once more; the button says so when that uses paid credits.

If the server stops in the middle of a check, the check goes on by itself about 5 minutes after the start. What cannot go on is marked failed and appears in the list.

- `GET http://localhost:8080/api/health` returns `{"status":"ok"}` when the server is answering. Put the same check in your monitoring tool.
- Docker runs that check every 30 seconds and marks the container unhealthy after three failures (`Dockerfile`). `docker compose ps` shows the state.
- Logs: `docker compose logs --tail 200 app`. Add `-f` to follow. Each failed request is logged with its path and error code; unexpected errors are logged in full. The database logs are in `docker compose logs db`.

## Updates

Follow **How to update to a new version** in [deployment.md](deployment.md). Back up first.

## Backups

Back up the database and the key folder together, every day. The scripts `scripts/backup.ps1` (Windows) and `scripts/backup.sh` (Linux) do both into a dated folder, check the copy, and keep the last 14. The restore scripts do the reverse. Testing a restore on a second machine is part of the procedure in [backup-restore.md](backup-restore.md).

## Accounts people manage themselves

Each person can do these from **Settings**:

- **Security:** change the password (they need the current one, unless the account has no password yet and they signed in with Google in the last ten minutes); confirm their email address (a link valid for one day, opened in the browser where they are signed in); see the devices they are signed in on, and sign out the others.
- **Sign in with Google:** only works for people who already have an account or an invitation. A Google sign-in with neither is refused.
- **Connected agents:** the AI assistants that were given access through OAuth. Each can be disconnected here.
- **API keys:** keys for scripts and AI clients. Each key can be deleted here.
- **Delete account:** removes the person at once. Each team they belong to is handled first: the only owner of a team with other people in it must make someone else the owner, or remove those people, before the account can be deleted. A team nobody else is in is deleted with the account.

A password reset does **not** switch off API keys or connected agents. If a person's key or agent may have been exposed, they delete the key under API keys and disconnect the agent under Connected agents. AI helper connections are set by the administrator on the Integrations page, under the AI helper card.

## Reset a password

A person resets their own password from the sign-in page, with the emailed link. The link works once, for one hour, and signs out every device. This needs the Email card to be connected.

Without email, run this on the server:

```sh
docker compose exec app dotnet Seo.Api.dll reset-password you@example.com "new password"
```

- The new password must be 8 to 128 characters.
- It ends every session of that account, so the person must sign in again.
- If the email address is not an account, the command stops with an error and nothing changes.
- The password is part of the command, so it stays in the shell's history. Clear the history afterwards if the machine is shared.
- As with the emailed link, this does not switch off API keys or connected agents (see above).

## Email

Email is for alerts, the Monday report, the connection test, invitations, password reset links and address confirmation. It is set up on the Email card. Without it, the app says so: invitations become links you pass on, and a person must ask you to reset their password. The reset email goes to the person's own email address. The link in it opens SEO Center at `PublicUrl` when that is set, otherwise at the web address where that person last used the app.

## Troubleshooting

| What the person sees | Likely cause | What to do |
| --- | --- | --- |
| "Registration is closed. Ask an administrator for an invitation." | Sign-up is closed: only invited addresses can make an account | Invite them (see Users and roles), or open sign-up under Customers on the Integrations page |
| "Invalid email or password" | Wrong details, or a typo | Check the email; reset the password with the command above if needed |
| The reset email never arrives | Email is not connected, the address has no account here, it went to spam, or they asked twice within a minute | Send a test from the Email card, check the address and the spam folder, then ask for one new link. The command above always works |
| "This reset link is no longer valid. Request a new one." | The link was used, is older than an hour, or was copied wrongly | Ask for a new link |
| `signup_closed` after Sign in with Google | The Google address has no account and no invitation | Invite them |
| Too many attempts (status 429) | More than 10 sign-in or sign-up tries from one address in a minute | Wait a minute and try again |
| "Your organization role does not allow this action." | Their role is too small for the step | An owner or administrator does it, or changes their role |
| "Only an administrator can change integrations." | Not an owner or administrator of their team | The team's owner makes the change |
| "... is set up once for this whole server, by the team that runs it." | Google sign-in and outgoing email are shared | The team that runs the server makes the change |
| "The saved value can no longer be read. Enter it again." | The key folder was lost or replaced | Restore the key folder from backup, or enter the value again |
| "This API key isn't valid. Create a new one in Settings." | The key was deleted, disabled, expired, or belongs to another organization | Make a new key in Settings and update the AI client |
| "This connection has ended. ..." or invalid token on the MCP server | The OAuth connection was revoked or expired | Reconnect the AI client |
| "You no longer have access to this organization." | The person left the organization | Invite them again if needed |
| "The {service} account is out of credit." | The AI provider has no credit left | Add credit at the provider, or choose a free AI helper on the Integrations page |
| "{service} did not accept the API key." | Wrong, expired or copied with a space | Copy the key again from the service and save it |
| "Google does not know this client ID and secret." | Wrong client, or extra spaces | Copy both again from the Google client |
| Google asks people to connect again every 7 days | The Google app is still in testing | Publish the app on Google's sign-in screen (see the Google card) |
| "Open PageRank only accepts a free key from one internet address..." | The server's public address changed | Set the new IPv4 on the Open PageRank account page; the card says which one |
| "Nobody has written to your bot yet." | Telegram needs one message to the bot | Open the bot, press Start, send a message, then press Connect |
| "The mail server did not accept this user name and password." | Gmail needs an app password; a normal password does not work | Create an app password and save it |
| Alerts do not arrive | The channel is not connected, or the person did not choose it | Test the connection on Integrations, then choose the channel on the Monitor page |
| Monitor counts nothing as down; the log says "this server seems to be offline" | The server could not reach its check address (`Monitor:ControlUrl`, default `https://example.com/`) | Check the server's internet connection. Failures are not counted while it is offline |
| "Ollama is not answering" | The local AI is not running, or the address is wrong | Start it on the same computer. Without Docker, use `localhost` in the server address instead of `host.docker.internal` |
| The app will not start, port in use | Another program uses port 8080 or 5434 | Set `APP_PORT` or `DB_PORT` in `.env` (see `.env.example`), then start again |
| "Something went wrong" | An unexpected error | Read the log (`docker compose logs --tail 200 app`) and keep the time of the error |

If a row does not match, the last step is always the log.
