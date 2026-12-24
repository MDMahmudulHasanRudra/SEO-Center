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
| Change server-wide service keys (Integrations page) | Installer's organization | Installer's organization | No |

Nobody can remove the owner or change the owner's access. API keys and connected apps (Claude, ChatGPT)
belong to one person in one organization, and can do what that person can do at that moment. Removing the
person ends their access at once.

## Keys the whole server shares

The server has one set of service keys. The **installer's organization** is the one created first.

- Only its owner and admins can add, test or remove keys. A saved key is never shown again, only its last
  four characters, and only to those people.
- Everyone else sees only whether a service is connected.
- Its chat channels (Slack, Telegram, Discord, ntfy) and its Bing Webmaster account hold that team's own
  data, so only its projects may use them.
- Other organizations on the same server do use the shared keys for research, and that can cost the
  installer money. The server is meant for one company; do not give access to people you would not pay for.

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

## People without a team

Only the very first person to sign up gets an organization. Someone who was removed, or who signed up from an
invitation and has not accepted it yet, can sign in but sees one page: "You are not in a team". They can use
nothing, and so spend nothing, until an administrator invites them again.
