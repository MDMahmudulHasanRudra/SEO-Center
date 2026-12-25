# Selling SEO Center as a service: what is ready, what is not

One server can hold many customers. Each customer has their own team, people, websites, reports and keys, and nobody sees another customer's data ([permissions.md](permissions.md)). There are no plans and no payments in the app: nobody pays it. This page lists what is still missing to charge for it.

## Decide first

1. **Who may come in?** Customers arrive from Chithii ([chithii.md](chithii.md)), or sign up by themselves while **Customers, Let anyone create an account** is on. It is off until the server team switches it on.
2. **Who pays for the data?** Each customer connects their own keys and pays those services directly. To sell data as part of the price instead, the owner's keys would need metered use, which is not built.

## What a paid service needs

| Piece | Today | Needed |
| --- | --- | --- |
| Separate data and keys | Done, per team | |
| Sign-up | Done: a switch for open sign-up | Confirmed email and protection against robots, before advertising it widely |
| Plans and limits | None; only technical limits | Plans in the database, a check before each paid or heavy action |
| Usage | What data providers charged is already recorded per organization and project (`provider_costs`) | A monthly total against the plan |
| Payment | Off on purpose (`Features/Hosted.cs`) | Checkout, a signed webhook, renewals, failed payments, cancellation, invoices |
| Legal | None | Terms, privacy policy, refund rules, tax |
| Provider rules | Each team uses its own accounts | Read each provider's terms: free plans often forbid reselling |

Rules for the payment part, whichever provider is chosen: card numbers never touch this server; a plan changes only after the provider confirms it from server to server, never because the browser came back to a "success" page; every message from the provider may arrive twice and must count once.

## Payment providers, for a business in Bangladesh

Checked in December 2026 by web search. Ask each provider before building anything.

| Provider | What was found | Not confirmed |
| --- | --- | --- |
| bKash | Has a [subscription service](https://www.bkash.com/page/subscription-payment-terms-conditions): the customer approves a fixed amount and a payment cycle | What a merchant must provide to get it |
| SSLCOMMERZ | [Local gateway](https://developer.sslcommerz.com/doc/v4/); payments are confirmed with its own validation call | Whether it can charge again by itself each month |
| Paddle | Sells on your behalf and handles foreign taxes; its [country list](https://developer.paddle.com/concepts/sell/supported-countries-locales) has Bangladesh | That list is about the platform. Whether a seller in Bangladesh is approved and paid out is a question for Paddle |
| Stripe | A [third-party guide](https://www.worldfirst.com/sasia/blog/business-banking-insights/stripe-guide-south-asia/) says businesses registered in Bangladesh cannot open an account | Stripe's own list was not seen |

Suggested order: give the first few customers a team here and invoice them by hand. Build plans and payment only when that becomes too much work.
