import { DeclineState, NotificationKind } from "@/shared/notifications";
import type { GscSearchAnalyticsRow } from "@/server/lib/gscClient";
type Checkpoint = {
    endDate: string;
    decline: DeclineState;
    lastWin: string | null;
};
export declare function compareSearchWeeks(rows: Pick<GscSearchAnalyticsRow, "keys" | "clicks">[], endDate: string, previous: Checkpoint | null): {
    checkpoint: {
        endDate: string;
        decline: DeclineState;
        lastWin: string | null;
    };
    event: {
        kind: NotificationKind.Decline | NotificationKind.Win;
        clicks: number;
        previousClicks: number;
        endDate: string;
    } | null;
} | null;
export {};
