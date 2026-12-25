# Who can do what

Every person works inside an **organization**. An organization never sees or changes another one's projects,
reports, keywords, connections, people or spending.

## Roles

| Role | Who | Projects |
| --- | --- | --- |
| Owner | Created the organization. Exactly one. | All |
| Admin | Invited with "all projects" | All |
| Member | Invited with chosen projects | Only the chosen ones |

To a member, a project they were not given does not exist: its pages, files, notifications, reports,
AI assistant tools and weekly messages are all closed.

## What each role can do

| Action | Owner | Admin | Member |
| --- | --- | --- | --- |
| Use the SEO tools in a project: research, keywords, rank tracking, checks, reports (also sharing and deleting them), local tracking, alerts, chat | Yes | Yes | Yes, in their projects |
| Start a site check, change a project's name, website and market | Yes | Yes | Yes, in their projects |
| Create, archive, restore or permanently delete projects; delete a site check | Yes | Yes | No |
| Connect or disconnect Google and analytics accounts, crawler access, embed links | Yes | Yes | No |
| Invite people, change their access, remove them, rename the organization | Yes | Yes | No |
| See what outside services cost, by project | Yes | Yes | No |
| Hand over ownership | Yes | No | No |
| Connect services and change the team's keys (Integrations page) | Yes | Yes | No |
| Open sign-up, Sign in with Google, outgoing email, the server's health | Server team only | Server team only | No |

Nobody can remove the owner or change the owner's access. API keys and connected apps (Claude, ChatGPT)
belong to one person in one organization, and can do what that person can do at that moment. Removing the
person ends their access at once.

## Whose keys

Every team connects its own services on the Integrations page, and only that team uses and pays for them.

- A team's owner and admins add, test and remove its keys. A saved key is never shown again, only its last
  four characters, and only to them. The team's members see only whether a service is connected.
- Another team sees nothing of it, and never falls back on somebody else's key: without its own key, a paid
  feature simply asks for one. The same goes for chat channels, Bing, monthly allowances and stored answers.
- The **server team** is the one that made the first account. Keys written in `.env` are its keys. It stays
  the server team for good, and cannot be deleted while other teams use the server.
- Two services are one for the whole server, and only the server team's owner and admins set them: **Sign in
  with Google** (each person still connects their own Google account) and **outgoing email**.
- AI programs on the server's own machine (Ollama, LM Studio) are offered to the server team only.

## Links that work without signing in

- **Shared report link** (`/s/...`): anyone with the link reads that one report, until sharing is turned off
  or the project is archived.
- **Embed link** (`/e/...`): anyone with the link sees the read-only widgets of one project, until it is turned
  off, the project is archived, or the person who made it is no longer an owner or admin.

## Good to know

- Crawler access saved for a website is used for site checks of that same website by any project in the
  same organization.
- A member can turn a project's chat-channel alerts on or off in the projects they were given.

`TenantTests` checks all of this: it calls every function and tool as an outsider and as a limited member.
`CustomerTests` puts two customers side by side with their own keys, chats and allowances.

## Who gets a team

The first person to sign up gets the server team. After that:

- **Sign-up closed** (the usual state): only invited people can make an account.
- **Sign-up open**: anybody can make an account and gets a new, empty team of their own. The server team's
  owner or admins switch it under **Customers** on the Integrations page. Someone who came with an
  invitation joins that team instead.

Someone who was removed, or who has not accepted their invitation yet, can sign in. While sign-up is closed
they see one page: "You are not in a team", and can use nothing until an administrator invites them again.
While it is open they get a team of their own.
