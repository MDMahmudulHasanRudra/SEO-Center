import type { LighthouseCategory } from "@/shared/lighthouse";
import { type StoredLighthouseIssue } from "@/server/lib/lighthouseStoredPayload";
type ExportMode = "full" | "issues" | "category";
type LighthouseIssueReport = {
    issues: StoredLighthouseIssue[];
    hasIssueDetails: boolean;
};
export declare function readStoredLighthousePayload(payloadJson: string, categoryFilter?: LighthouseCategory): {
    storedPayload: {
        version: 2;
        source: "dataforseo-lighthouse";
        hasIssueDetails: boolean;
        metadata: {
            requestedUrl: string;
            finalUrl: string;
            strategy: "desktop" | "mobile";
            fetchedAt: string;
            lighthouseVersion: string | null;
            taskId: string | null;
            cost: number | null;
        };
        scores: {
            performance: number | null;
            accessibility: number | null;
            "best-practices": number | null;
            seo: number | null;
        };
        metrics: {
            firstContentfulPaint: {
                score: number | null;
                displayValue: string | null;
                numericValue: number | null;
            };
            largestContentfulPaint: {
                score: number | null;
                displayValue: string | null;
                numericValue: number | null;
            };
            totalBlockingTime: {
                score: number | null;
                displayValue: string | null;
                numericValue: number | null;
            };
            cumulativeLayoutShift: {
                score: number | null;
                displayValue: string | null;
                numericValue: number | null;
            };
            speedIndex: {
                score: number | null;
                displayValue: string | null;
                numericValue: number | null;
            };
            timeToInteractive: {
                score: number | null;
                displayValue: string | null;
                numericValue: number | null;
            };
            interactionToNextPaint: {
                score: number | null;
                displayValue: string | null;
                numericValue: number | null;
            };
            serverResponseTime: {
                score: number | null;
                displayValue: string | null;
                numericValue: number | null;
            };
        };
        issues: {
            category: "accessibility" | "best-practices" | "performance" | "seo";
            auditKey: string;
            title: string;
            description: string;
            score: number | null;
            scoreDisplayMode: string | null;
            displayValue: string | null;
            impactMs: number | null;
            impactBytes: number | null;
            severity: "critical" | "info" | "warning";
            items: string[];
        }[];
    } | null;
    report: LighthouseIssueReport;
};
export declare function buildLighthouseExportFile(input: {
    idField: "auditId" | "resultId";
    idValue: string;
    finalUrl: string;
    strategy: "mobile" | "desktop";
    createdAt: string;
    payloadJson: string;
    mode: ExportMode;
    category?: LighthouseCategory;
}): {
    filename: string;
    content: string;
};
export {};
