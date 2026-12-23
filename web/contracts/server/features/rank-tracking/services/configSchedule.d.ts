import type { RankCheckScheduleTime, RankTrackingConfig } from "@/types/schemas/rank-tracking";
export declare function resolveNextCheckAt(scheduleInterval: RankTrackingConfig["scheduleInterval"], scheduleTime: RankCheckScheduleTime | undefined): string | null;
