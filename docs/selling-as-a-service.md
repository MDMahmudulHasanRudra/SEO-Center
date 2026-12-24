# Selling SEO Center as a service: what is decided, what is not

Today SEO Center is an app one team installs for itself. The first person to sign up runs it, everyone else is invited, and nobody pays the app. This page lists what would have to change to sell it to customers, so the choice can be made with open eyes. Nothing here is built.

## Decide first

1. **Will it be sold at all?** If it stays an internal tool, stop here: nothing below is needed.
2. **One installation per customer, or one for everybody?** One per customer works with today's code: each customer gets their own server, database and keys, and pays by invoice. One for everybody is the usual SaaS, and needs everything below.
3. **Whose keys pay for the data?** Keys on the Integrations page belong to the whole installation, not to one organization. In a shared installation every customer would spend the owner's DataForSEO and AI balance. Either each organization gets its own keys (customers connect their own), or the owner pays and charges by use.

## What a shared service needs

| Piece | Today | Needed |
| --- | --- | --- |
| Sign-up | First account, then invitations | Open sign-up, confirmed email, protection against robots |
| Keys | One set per installation | Per organization, or metered use of the owner's keys |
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

Suggested order if the answer is yes: sell the first few customers their own installation and invoice them by hand. Build plans and payment only when that becomes too much work.
