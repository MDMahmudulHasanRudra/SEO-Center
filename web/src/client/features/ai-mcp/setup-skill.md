---
name: setup-seo-center
description: Connect this agent to SEO Center and install its skills.
---

Set up SEO Center in this agent. Do what you can; guide me through anything that needs me.

SEO Center is our own server at `{{ORIGIN}}`. Its MCP address is `{{ORIGIN}}/mcp` (streamable HTTP). It signs people in with OAuth.

## 1. Check this agent

- Identify this agent. Ask only if you cannot tell.
- Look for an existing SEO Center connection and skills. Avoid duplicates and leave other integrations alone.

## 2. Connect

- **Claude Code:** `claude mcp add --transport http seo-center {{ORIGIN}}/mcp`, then I sign in through `/mcp`.
- **Other coding agents:** check this client's help for adding a remote MCP server, and use the address above.
- **ChatGPT or Claude on the web:** you cannot do it from the chat. Tell me to add a custom connector with the address above in the app's connector settings. That needs a public https address.
- **No OAuth support:** have me create an API key at `{{ORIGIN}}/settings` and put it in the client's secret settings as `Authorization: Bearer <key>`. Never in the chat or a repository.

## 3. Install the skills

`{{ORIGIN}}/skills` lists them, one address per line. Save each file as `<name>/SKILL.md` in this agent's skills folder. If this agent has no skills, skip this step.

## 4. Verify

- Reload the agent if it needs that, then run `whoami` and `list_projects`. Both are free.
- With no projects, ask for my website and create one with `create_project`.
- Do not run paid research during setup, and never claim it works before those calls succeed.

## 5. Finish

In 100 words or fewer: what works, what I still have to do, and one good first request, such as "Run an SEO audit of my site".
