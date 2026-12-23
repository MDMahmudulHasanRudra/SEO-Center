import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { AiRun } from "@/shared/ai-visibility";
import type { SetAiScheduleInput } from "@/types/schemas/ai-visibility";
import { getTracker } from "./aiVisibilityState";
/**
 * Enables, reschedules or pauses tracking. The first enable also collects a
 * baseline now; an overdue next check is picked up by the scheduler.
 */
export declare function setSchedule(input: SetAiScheduleInput, billing: BillingCustomerContext): Promise<{
    state: Awaited<ReturnType<typeof getTracker>>;
    run: AiRun | null;
}>;
