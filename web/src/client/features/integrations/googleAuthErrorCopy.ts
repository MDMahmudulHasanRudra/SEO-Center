import { ACCOUNT_DELETION_SCHEDULED_ERROR } from "@/shared/account-deletion";
import { CHATGPT_EMAIL_NOT_VERIFIED_CODE } from "@/shared/chatgpt-sign-in";
import { SIGN_UP_EMAIL_REFUSED_CODE } from "@/shared/sign-up-email";

/**
 * Plain-language copy for OAuth failures, shared by the connect-surface
 * inline alert (GoogleLinkErrorAlert) and the /auth-error fallback page.
 * `code` is the `error` query param on the redirect: the provider's own error
 * code (access_denied), or one set by googleOAuth.ts / Better Auth.
 *
 * `providerLabel` ("Search Console" / "Google Analytics") is set when the
 * failure came from a connect flow; without it the copy reads as a sign-in
 * failure. The error page can't tell a Google sign-in from a ChatGPT one, so
 * that copy names neither.
 */
export function googleAuthErrorCopy(
  code: string,
  providerLabel?: string,
): { title: string; description: string } {
  const what = providerLabel ? `${providerLabel} connection` : "Sign-in";
  const provider = providerLabel ? "Google" : "the sign-in provider";

  switch (code) {
    case ACCOUNT_DELETION_SCHEDULED_ERROR:
      return {
        title: "This account is being deleted",
        description:
          "You asked us to delete this account, so it can't be signed in to. To keep it, email support@openseo.so before the deletion date.",
      };
    // Sign-in with Google or ChatGPT reached an existing account it may not
    // be attached to: the provider hasn't verified the email, or the account
    // never confirmed its own.
    case "account_not_linked":
      return {
        title: "This email already has an account",
        description:
          "Sign in with your email and password, then open Settings and choose Connect Google.",
      };
    case CHATGPT_EMAIL_NOT_VERIFIED_CODE:
      return {
        title: "Verify your email with ChatGPT first",
        description:
          "OpenAI hasn't verified the email on your ChatGPT account, so we can't create an SEO Center account from it. Verify it in ChatGPT, or sign up with Google or email.",
      };
    case SIGN_UP_EMAIL_REFUSED_CODE:
      return {
        title: "We can't accept that email address",
        description: "Sign up with a different one.",
      };
    case "signup_closed":
      return {
        title: "No account for that Google address",
        description:
          "Ask an administrator to invite that email address, then try again.",
      };
    case "email_not_verified":
      return {
        title: "Verify your email with Google first",
        description: "Google has not confirmed the email on that account.",
      };
    case "google_email_differs":
      return {
        title: "That is a different email address",
        description:
          "Choose the Google account with the same email as your SEO Center account.",
      };
    case "google_account_in_use":
      return {
        title: "That Google account is already used",
        description: "It signs in to another SEO Center account.",
      };
    case "sign_in_first":
      return {
        title: "Sign in first",
        description: "Sign in, then open the link in your email again.",
      };
    case "link_expired":
      return {
        title: "This link no longer works",
        description: "Ask for a new email from Settings.",
      };
    case "state_mismatch":
      return {
        title: `${what} didn't finish`,
        description:
          "The attempt expired or was interrupted. Try again in a single browser tab and finish the steps within 10 minutes. If it keeps happening, make sure your browser allows cookies for this site.",
      };
    case "access_denied":
      return {
        title: `${what} was canceled`,
        description:
          "The permission screen was closed or declined. Try again whenever you're ready.",
      };
    case "scope_not_granted":
      return {
        title: `${what} is missing a permission`,
        description: `SEO Center didn't get access to your ${providerLabel ?? "Google"} data because a box on Google's permission screen wasn't checked. Try again and check every box before you continue.`,
      };
    case "connection_save_failed":
      return {
        title: `${what} didn't finish`,
        description:
          "We couldn't save the connection. Please try again — if it keeps failing, contact support.",
      };
    default:
      return {
        title: `${what} didn't finish`,
        description: `Something went wrong while talking to ${provider}. Please try again — if it keeps failing, contact support.`,
      };
  }
}
