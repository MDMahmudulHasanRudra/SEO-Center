# Getting started

SEO Center checks your website, tracks where it appears on Google, watches its traffic and tells you when something goes wrong. This guide is for someone who is new to it. You do not need to be technical. Your administrator set the app up; if a step asks for something you cannot do, ask them.

Most of it works with no setup at all. Connecting Google and some paid services make the numbers richer; the administrator does those.

## 1. Open the app and create your account

1. Open the address your administrator gave you. On the computer that runs the app, it is http://localhost:8080.
2. If nobody has an account yet, the first sign-up creates the account and makes you the owner. Everyone else needs an invitation from someone in the team, unless the people who run the server opened sign-up: then **Create an account** on the sign-in page gives you a team of your own.
3. Enter your email address and a password of at least 8 characters, twice. If the administrator has set up Sign in with Google, you can use your Google account instead, once you have an account or an invitation.

If you forget your password, choose the password reset link on the sign-in page. The app emails you a link that works once, for one hour, and signs out every device. If no email arrives, ask the person who runs SEO Center; see [admin-guide.md](admin-guide.md#reset-a-password).

## 2. Tell it your website

After the first sign-in the app asks for your website's address. It checks the site at once and shows the three things to fix first. The same steps then offer to connect Google, which you can skip.

A **project** is one website. To add another, open the project menu at the top left and choose to create one. Only owners and administrators can create projects. People who were invited with a chosen list of projects see only those.

## 3. Check your website

1. Open **Website check** in the menu on the left.
2. Start a check. By default it reads up to 50 pages of the site. The number of pages can be set from 10 to 10,000.
3. Wait until it finishes. The page then lists what it found: missing titles, broken links, images without a description, and similar. Open one to see which page has it and what to change.

You do not need any connection for this. **Free tools** work the same way: 17 small tools, such as a page checker, a title maker that also writes Bangla, a picture checker and a comparison with a competitor's page.

## 4. Watch the site

Open **Site monitor** and press **Start watching**. It looks at your site about every five minutes. A site counts as down after two failed checks in a row, and the app says when it is back up. Under **Where alerts go** you choose who is told (see 7).

## 5. Connect services (optional)

Administrators connect services on the **Integrations** page. There are three ways, and all three test the key before they save it:

- **Quick connect**: paste any key into the one box. The app works out which service it belongs to. If it could be more than one, it asks.
- **Set up everything free**: a list of the free services, one after another, with the steps and about how many minutes each takes.
- **The card of a service**: what it unlocks, what it costs, and its steps. The AI helper can also be connected by signing in to OpenRouter, without copying a key.

### Connect Google (free, once)

Google gives you the real searches, clicks and positions for your site. The administrator sets this up once for the whole team on the **Integrations** page (the card called "Google Search Console and Analytics"). Then, for your project:

1. Open the project's **Integrations** page and find **This website**.
2. Connect your Google account. Google asks you to approve read-only access to your Search Console and Analytics data.
3. Choose the Search Console site and the Analytics property for this website.

If Google says the app is "not verified", choose **Advanced**, then **Continue**. It is the team's own app.

## 6. Read the results

- **Google results**: clicks, impressions and position from Google. Use it to see what changed recently.
- **Rankings**: the position of chosen keywords on Google, checked on a schedule. Google positions by city or country need a paid connection, which the administrator can add.
- **Website check**: the list of problems, with how serious each one is. Fix the ones on your most important pages first.
- **Site monitor**: whether the site is up, how long it took to answer, and the history of up and down events.

Each page explains its own numbers. Where a number is missing, the page says what to connect for it.

## 7. Set up alerts

Alerts tell you about problems without you having to look.

1. Open the project's **Site monitor** page and find **Where alerts go**.
2. Choose where you want them. Each person picks their own channels:
   - **Email**: needs email set up by the administrator.
   - **Telegram**, **Discord**, **Slack** and **ntfy** (the free phone app): each needs its address or token set up by the administrator on the **Integrations** page, then you choose it here.
3. Send a test to be sure it arrives.

Alerts can be about the site going down or coming back, a site check problem, a sharp fall in search clicks, and a short report each Monday.

## 8. Invite your team

Only owners and administrators can invite people.

1. Open **Settings**, then the organization page, then the team section, and choose to invite.
2. Enter the person's email address.
3. Choose a role:
   - **Admin** can see and change every project, and invite people. Admin is selected first.
   - **Member** sees only the projects you pick. A member needs at least one project picked before the invitation can be sent.
4. If email is connected, the app emails the invitation. If it is not, or the mail server refuses it, the app gives you a link to copy and send to the person yourself. The link works for 7 days. At most 20 invitations can wait at once, and 50 can be sent per day for your team.

The person opens the link, signs up with the same email address, and joins your team. If they already have an account, they sign in and accept.

## Words you will see

| Word | Means |
| --- | --- |
| Project | One website |
| Organization or workspace | The team that owns the projects |
| Owner | The one person who can hand the team over and manage everything |
| Administrator | Can create projects, connect services and invite people |
| Member | Sees only the projects they were given |
| Connection | A service the app is allowed to read, such as Google or a paid data service |
| Check | One run of a website check, a rank check or a monitor test |
