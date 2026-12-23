export declare const LOOPS_WEBHOOK_PATH = "/api/loops/webhook";
/** Receives Loops webhook events (`contact.unsubscribed`,
 *  `contact.mailingList.unsubscribed`, `email.hardBounced`,
 *  `email.spamReported`) and turns `product_updates_opt_in` off in Postgres
 *  so weekly reports and settings stay in sync with Loops. */
export declare function handleLoopsWebhookRequest(request: Request): Promise<Response>;
