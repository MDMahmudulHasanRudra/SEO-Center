# The autopilot

The autopilot looks for possible customers and improves your website on Google. You connect things once, then watch. It has two halves, **customers** and **website (SEO)**, each with its own switch. Code: `api/src/Seo.Api/Autopilot/`.

It promises no rankings and no sales.

## Setup and control

- Setup has short steps: what you sell, who buys it, where, true facts about you, who signs (with a postal address), how interested people go on, and your connections. It is pre-filled from your website where possible.
- Before anybody is written to you read sample messages and press Start. That is remembered as your approval.
- **Ask me first** is the default for messages, website changes and articles. Each has its own switch.
- **Pause** stops both halves. Anybody who can open the project may press it or start again. Starting and changing the switches needs the right to manage integrations.
- "Needs you" lists what only you can do. The activity list says what was done, in plain sentences. The Monday report has two lines about it.

## Rules it keeps

- Nobody is written to first unless it is switched on and not paused, you approved the samples, the rule for their country and kind of address allows it, they are not blocked, the mailbox may write first and today's limit is not reached.
- Unsubscribe, "stop", a complaint or a hard bounce blocks at once and for good. The block stays when the lead is deleted (only a fingerprint of the address is kept).
- First contact is by email only. WhatsApp is only a link with a prepared text that a person sends.
- No scraping of Google, Facebook, LinkedIn or Instagram. Email addresses are never guessed. No tracking pixels or rewritten links.
- Every website change is written down before it is made, so it can be undone. It does not delete pages or change addresses, and writes no reviews, ratings or guarantees.

## Finding customers

- Businesses come from the open Overture Maps data for the areas and kinds you chose. It needs the `duckdb` program on the server (in the Docker image). Without it you are told so, and adding or importing leads still works. An area is copied once and reused for 30 days.
- It reads a business's own website, following `robots.txt`, at most the home page and four more, two seconds apart. A refused or slow answer counts as unknown, never as broken.
- Score 0 to 100: how well they fit (30), how they can be reached (40), how much help they could use (30).
- Every hour it tries to keep 60 good, unwritten leads ready.
- The Leads page: search, filters, board by stage, notes, value, add by hand, CSV import and export, "Don't contact again", delete.

## Your mailbox

Mail goes out from your own address and answers are read there. Gmail (and Google Workspace), Outlook and Yahoo can only answer, not write first, because their rules forbid writing to strangers. To write first, use a mailbox on your own domain. SPF, DKIM and DMARC of your domain are checked, with the record to add.

## Writing and answering

- Messages are at most 90 words: who writes and why, one or two things checked on their website, your offer, one question, your name, business and postal address, where their address was found, and how to stop.
- Sent 09:00 to 17:00 their time on working days. New mailboxes start slowly (5, 10, 15, 25, 35, then 50 a day); your own limit counts when it is lower. At most three a day to one company domain.
- Up to two follow-ups, after 4 and 10 days, none after any answer.
- Answers are read every five minutes. Simple questions are answered from your facts only; prices, refunds, legal matters, anger and anything unsure wait for you.
- It pauses itself when too many mails come back (more than 3 in 100), when a mail server refuses it as unwanted, or on a legal threat.
- Approving messages and answering by hand needs the right to manage integrations. With "ask me first" on, automatic answers wait for a yes too.

## The law

This is not legal advice; you are responsible for what is sent in your name. The design is careful: where a country's rule is unclear or needs consent first, nobody there is written to unless they asked. Today a first email is possible to business addresses in the United States, Canada, the United Kingdom (companies only), Singapore, India and Bangladesh (only general addresses such as info@). Every other country is a no. The table with its sources is `OutreachRules.cs`; have it checked by somebody who knows your country's law. Every first message carries the sender's postal address and a way to stop.

## Forms on your website

A contact form and a "free website check" form, as a hosted page `/f/{key}` or a script for your site, plus WhatsApp and call buttons. No cookies. The consent sentence is stored word for word with each entry. Spam is limited by a hidden field, the time taken to fill in, and limits per visitor (5 in 10 minutes, 30 a day) and per website (200 a day).

## Your website

- Connect WordPress (its own approve page, or an application password), GitHub (changes arrive as pull requests you merge), or use copy and paste, where you get the exact text and it is checked afterwards.
- Undo puts the old text back, unless a person changed the page since.
- Once a day it proposes better titles and descriptions, links between your pages, facts about your business for Google, and warns about falling or missing pages. At most 5 changes a day, one per page in 42 days, at most 10 waiting. Later each is compared with the rest of the site.

## Articles

- Ideas come from searches your site appears for without a fitting page, or from what people type about what you sell. You can add, reorder and reject them.
- Needs an AI helper and at least two true facts. At most the number you set per week (never more than 2), and none while two wait to be read.
- A quality check holds back claims you did not state, unknown numbers or addresses, links to other sites, copied or too short text, and health, money or legal advice.
- It stops writing when Google does not show more than 3 in 10 of the older articles.

## Chat

A chat button on every page can show what the autopilot is doing, pause or start it, and show the cards to connect services. It never sends, publishes or approves. A key pasted into the chat is masked before it is sent on.

## Chithii

Optional. Open **Integrations → Chithii**:

| Field | What it is |
|---|---|
| Chithii address | `https://chithii.com` unless you run your own |
| API key | Starts `ga_`, with permission to add leads (`leads:write`) |
| Chat link or chat key | `…/c/<key>` or the website chat key |
| Webhook secret | From the webhook you add in Chithii, so won and lost come back |

After the first save the card shows your webhook address (`…/hooks/chithii/{key}`). Removing the connection makes a new address the next time.

- An interested lead is posted to Chithii once, with a summary (at most 4,000 characters). Chithii does not check for duplicates, so when its answer is lost the post is **not** repeated and you are asked to look. When Chithii is down or refuses the key, it is tried again for several days, then you are asked to add the person yourself. Nothing is posted while paused.
- When somebody marks the lead won or lost in Chithii, it moves here too. Other stages are ignored. Messages are not copied between the two.
- How interested people go on follows your choice: just reply, WhatsApp, call, a page, or your Chithii chat (with a short reference in `utm_campaign`).
- The card also shows the line of code that puts Chithii's chat on your own website.

## Settings

| Setting | Meaning |
|---|---|
| Business, what you sell, ideal customer, offer | Used to find people and to write |
| Kinds and areas | What businesses to look for, and where |
| True facts, "never say" | Texts may use no other numbers or claims |
| How interested people go on | reply, WhatsApp, Chithii, call, link |
| Sender name, business, postal address, phone | In every message |
| Language | English or Bangla |
| Time zone | Default Asia/Dhaka |
| Most new people a day | 1 to 50, default 20 |
| Most articles a week | Default 1, never over 2 |
| Two halves, three "ask me first" switches, Pause | See above |

For whoever runs the server: `PublicUrl` (needed for links that work from outside, including the webhook), `Places:DuckDb` and `Places:Extensions` (the DuckDB program and its extensions), `Finder:GapSeconds` (pause between requests to one website, default 2).
