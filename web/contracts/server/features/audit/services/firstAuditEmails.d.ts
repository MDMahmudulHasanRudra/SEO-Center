/** Emails each user the results of the first audit they complete. Most
 *  start it by adding their website during onboarding. When the crawler was
 *  blocked on most pages the email is a different one: how to let it in. */
export declare function sendFirstAuditEmails(): Promise<void>;
