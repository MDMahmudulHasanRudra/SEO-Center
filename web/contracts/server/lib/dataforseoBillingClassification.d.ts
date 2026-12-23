import { AppError } from "@/server/lib/errors";
import type { ErrorCode } from "@/shared/error-codes";
type DataforseoBillingClassifier = (status: number | undefined, details: string, path: string) => AppError | null;
/**
 * Maps DataForSEO balance/payment failures for a given API section to a typed
 * billing error. Feature-enablement is no longer classified: Backlinks and AI
 * Optimization are included in every DataForSEO account, so the only remaining
 * account-level failure is a depleted balance.
 */
export declare function createDataforseoBillingClassifier(config: {
    pathPrefix: string;
    billingIssueCode: ErrorCode;
    billingIssueMessage: string;
}): DataforseoBillingClassifier;
export {};
