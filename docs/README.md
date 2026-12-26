# SEO Center documentation

SEO Center is a self-hosted SEO workspace: website checks, keyword and rank tracking, Search Console and analytics, AI visibility, alerts and reports, with an MCP server for AI assistants. These documents explain what it does, how it is built, how to run and change it, and how to look after it. Pick the file for your job in the table. The first paragraph of each file says what it covers.

| Document | What it covers | Who it is for |
| --- | --- | --- |
| [product.md](product.md) | What SEO Center is, its modules, what is free, what needs a key, what it does not do, its limits | Anyone deciding to use it, and new team members |
| [getting-started.md](getting-started.md) | First sign-in, the first website check, Google, reading results, alerts, inviting people | New customers and team members who are not technical |
| [autopilot.md](autopilot.md) | Finding customers, writing to them and improving the website by itself: setup, rules, limits | Owners, and administrators |
| [admin-guide.md](admin-guide.md) | Users and roles, connections, spend, health, updates, backups, password reset, troubleshooting | The person who runs the server |
| [architecture.md](architecture.md) | The parts, the path of one request, jobs, how keys are stored, how outside services plug in, how to add a function, integration or job | Developers changing the code |
| [database.md](database.md) | Tables by area, how they relate, how schema changes are made, personal data and secrets | Developers and administrators |
| [api.md](api.md) | `/api/rpc`, sign-in and `/api/auth`, API keys and `/mcp`, error codes, limits, worked examples, every function | Developers and people connecting AI assistants |
| [integrations.md](integrations.md) | One section per outside service: what it gives, cost, where the key comes from, what is sent, how it is tested, common messages | Administrators and developers |
| [testing.md](testing.md) | Running the tests, what they cover and do not cover, adding one, checks before a release | Developers and whoever releases |
| [deployment.md](deployment.md) | Putting SEO Center on a server with its own address and https; updates | Administrators installing it |
| [backup-restore.md](backup-restore.md) | Making, checking and restoring backups of the database and key folder | Administrators |
| [security.md](security.md) | How the server is protected | Administrators and reviewers |
| [permissions.md](permissions.md) | Who may do what, by role | Administrators and developers |
| [feature-status.md](feature-status.md) | Which functions work, and with which connections | Administrators and developers |
| [selling-as-a-service.md](selling-as-a-service.md) | What would have to change to sell it to customers, and the open choices | Whoever decides about the business |

The root [README.md](../README.md) has the first start with Docker and the commands for working on the code. The file `OPEN-SEO-LICENSE.txt` in this folder is the notice of the upstream project and stays with the code.
