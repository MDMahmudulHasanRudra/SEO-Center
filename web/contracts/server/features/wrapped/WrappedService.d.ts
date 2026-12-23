import { type WrappedPeriod } from "@/server/features/wrapped/wrappedPerformance";
import type { EnsuredProject } from "@/middleware/ensure-user/types";
type WrappedProject = Pick<EnsuredProject, "id" | "organizationId" | "name" | "domain" | "createdAt">;
/** The project's SEO Wrapped deck, worked out once per Search Console
 *  connection and kept: the popup check on every app open reads it instead
 *  of querying Google again. It sits with the project's other Search Console
 *  copies, which disconnecting or deleting the project removes. Null until
 *  the project has a Search Console property. */
declare function getDeck(project: WrappedProject): Promise<{
    period: WrappedPeriod;
    wins: import("@/shared/seo-wrapped").WrappedWin[];
    project: {
        name: string;
        domain: string;
    };
    search: {
        clicks: number;
        impressions: number;
        position: number | null;
        prevClicks: number;
        prevImpressions: number;
        prevPosition: number | null;
        weeklyClicks: number[];
        prevWeeklyClicks: number[];
        weeklyImpressions: number[];
        topQuery: {
            key: string;
            clicks: number;
            prevClicks: number;
            weeklyClicks: number[];
            prevWeeklyClicks: number[];
        } | null;
        topPage: {
            key: string;
            clicks: number;
            prevClicks: number;
            weeklyClicks: number[];
            prevWeeklyClicks: number[];
        } | null;
    } | null;
    rankings: {
        compared: number;
        top10Before: number;
        top10Now: number;
        improved: number;
        declined: number;
        climbers: import("@/server/features/wrapped/wrappedPerformance").WrappedClimber[];
        weeklyTop10: (number | null)[];
    } | null;
    activity: {
        audits: number;
        pagesCrawled: number;
        rankChecks: number;
        aiChecks: number;
        reports: number;
        savedKeywords: number;
        days: {
            [k: string]: number;
        };
    } | null;
} | null>;
/** The deck only when the project grew, which is all the one-time popup
 *  shows. */
declare function getPositiveDeck(project: WrappedProject): Promise<{
    period: WrappedPeriod;
    wins: import("@/shared/seo-wrapped").WrappedWin[];
    project: {
        name: string;
        domain: string;
    };
    search: {
        clicks: number;
        impressions: number;
        position: number | null;
        prevClicks: number;
        prevImpressions: number;
        prevPosition: number | null;
        weeklyClicks: number[];
        prevWeeklyClicks: number[];
        weeklyImpressions: number[];
        topQuery: {
            key: string;
            clicks: number;
            prevClicks: number;
            weeklyClicks: number[];
            prevWeeklyClicks: number[];
        } | null;
        topPage: {
            key: string;
            clicks: number;
            prevClicks: number;
            weeklyClicks: number[];
            prevWeeklyClicks: number[];
        } | null;
    } | null;
    rankings: {
        compared: number;
        top10Before: number;
        top10Now: number;
        improved: number;
        declined: number;
        climbers: import("@/server/features/wrapped/wrappedPerformance").WrappedClimber[];
        weeklyTop10: (number | null)[];
    } | null;
    activity: {
        audits: number;
        pagesCrawled: number;
        rankChecks: number;
        aiChecks: number;
        reports: number;
        savedKeywords: number;
        days: {
            [k: string]: number;
        };
    } | null;
} | null>;
export declare const WrappedService: {
    getDeck: typeof getDeck;
    getPositiveDeck: typeof getPositiveDeck;
};
export {};
