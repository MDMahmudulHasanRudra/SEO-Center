import { z } from "zod";
export type RawLighthouseAudit = {
    title?: string;
    description?: string;
    score?: number | null;
    scoreDisplayMode?: string;
    displayValue?: string;
    numericValue?: number;
    details?: {
        overallSavingsMs?: number;
        overallSavingsBytes?: number;
        /** Newer "insight" audits report a single object instead of a list. */
        items?: Array<Record<string, unknown>> | Record<string, unknown>;
    };
};
export type RawLighthouseCategory = {
    score?: number | null;
    auditRefs?: Array<{
        id?: string;
    }>;
};
declare const storedLighthouseMetricsSchema: z.ZodObject<{
    firstContentfulPaint: z.ZodObject<{
        score: z.ZodNullable<z.ZodNumber>;
        displayValue: z.ZodNullable<z.ZodString>;
        numericValue: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
    largestContentfulPaint: z.ZodObject<{
        score: z.ZodNullable<z.ZodNumber>;
        displayValue: z.ZodNullable<z.ZodString>;
        numericValue: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
    totalBlockingTime: z.ZodObject<{
        score: z.ZodNullable<z.ZodNumber>;
        displayValue: z.ZodNullable<z.ZodString>;
        numericValue: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
    cumulativeLayoutShift: z.ZodObject<{
        score: z.ZodNullable<z.ZodNumber>;
        displayValue: z.ZodNullable<z.ZodString>;
        numericValue: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
    speedIndex: z.ZodObject<{
        score: z.ZodNullable<z.ZodNumber>;
        displayValue: z.ZodNullable<z.ZodString>;
        numericValue: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
    timeToInteractive: z.ZodObject<{
        score: z.ZodNullable<z.ZodNumber>;
        displayValue: z.ZodNullable<z.ZodString>;
        numericValue: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
    interactionToNextPaint: z.ZodObject<{
        score: z.ZodNullable<z.ZodNumber>;
        displayValue: z.ZodNullable<z.ZodString>;
        numericValue: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
    serverResponseTime: z.ZodObject<{
        score: z.ZodNullable<z.ZodNumber>;
        displayValue: z.ZodNullable<z.ZodString>;
        numericValue: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
}, z.core.$strip>;
declare const storedLighthouseIssueSchema: z.ZodObject<{
    category: z.ZodEnum<{
        accessibility: "accessibility";
        "best-practices": "best-practices";
        performance: "performance";
        seo: "seo";
    }>;
    auditKey: z.ZodString;
    title: z.ZodString;
    description: z.ZodString;
    score: z.ZodNullable<z.ZodNumber>;
    scoreDisplayMode: z.ZodNullable<z.ZodString>;
    displayValue: z.ZodNullable<z.ZodString>;
    impactMs: z.ZodNullable<z.ZodNumber>;
    impactBytes: z.ZodNullable<z.ZodNumber>;
    severity: z.ZodEnum<{
        critical: "critical";
        info: "info";
        warning: "warning";
    }>;
    items: z.ZodArray<z.ZodString>;
}, z.core.$strip>;
export declare const storedLighthousePayloadSchema: z.ZodObject<{
    version: z.ZodLiteral<2>;
    source: z.ZodLiteral<"dataforseo-lighthouse">;
    hasIssueDetails: z.ZodBoolean;
    metadata: z.ZodObject<{
        requestedUrl: z.ZodString;
        finalUrl: z.ZodString;
        strategy: z.ZodEnum<{
            desktop: "desktop";
            mobile: "mobile";
        }>;
        fetchedAt: z.ZodString;
        lighthouseVersion: z.ZodNullable<z.ZodString>;
        taskId: z.ZodNullable<z.ZodString>;
        cost: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
    scores: z.ZodObject<{
        performance: z.ZodNullable<z.ZodNumber>;
        accessibility: z.ZodNullable<z.ZodNumber>;
        "best-practices": z.ZodNullable<z.ZodNumber>;
        seo: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>;
    metrics: z.ZodObject<{
        firstContentfulPaint: z.ZodObject<{
            score: z.ZodNullable<z.ZodNumber>;
            displayValue: z.ZodNullable<z.ZodString>;
            numericValue: z.ZodNullable<z.ZodNumber>;
        }, z.core.$strip>;
        largestContentfulPaint: z.ZodObject<{
            score: z.ZodNullable<z.ZodNumber>;
            displayValue: z.ZodNullable<z.ZodString>;
            numericValue: z.ZodNullable<z.ZodNumber>;
        }, z.core.$strip>;
        totalBlockingTime: z.ZodObject<{
            score: z.ZodNullable<z.ZodNumber>;
            displayValue: z.ZodNullable<z.ZodString>;
            numericValue: z.ZodNullable<z.ZodNumber>;
        }, z.core.$strip>;
        cumulativeLayoutShift: z.ZodObject<{
            score: z.ZodNullable<z.ZodNumber>;
            displayValue: z.ZodNullable<z.ZodString>;
            numericValue: z.ZodNullable<z.ZodNumber>;
        }, z.core.$strip>;
        speedIndex: z.ZodObject<{
            score: z.ZodNullable<z.ZodNumber>;
            displayValue: z.ZodNullable<z.ZodString>;
            numericValue: z.ZodNullable<z.ZodNumber>;
        }, z.core.$strip>;
        timeToInteractive: z.ZodObject<{
            score: z.ZodNullable<z.ZodNumber>;
            displayValue: z.ZodNullable<z.ZodString>;
            numericValue: z.ZodNullable<z.ZodNumber>;
        }, z.core.$strip>;
        interactionToNextPaint: z.ZodObject<{
            score: z.ZodNullable<z.ZodNumber>;
            displayValue: z.ZodNullable<z.ZodString>;
            numericValue: z.ZodNullable<z.ZodNumber>;
        }, z.core.$strip>;
        serverResponseTime: z.ZodObject<{
            score: z.ZodNullable<z.ZodNumber>;
            displayValue: z.ZodNullable<z.ZodString>;
            numericValue: z.ZodNullable<z.ZodNumber>;
        }, z.core.$strip>;
    }, z.core.$strip>;
    issues: z.ZodArray<z.ZodObject<{
        category: z.ZodEnum<{
            accessibility: "accessibility";
            "best-practices": "best-practices";
            performance: "performance";
            seo: "seo";
        }>;
        auditKey: z.ZodString;
        title: z.ZodString;
        description: z.ZodString;
        score: z.ZodNullable<z.ZodNumber>;
        scoreDisplayMode: z.ZodNullable<z.ZodString>;
        displayValue: z.ZodNullable<z.ZodString>;
        impactMs: z.ZodNullable<z.ZodNumber>;
        impactBytes: z.ZodNullable<z.ZodNumber>;
        severity: z.ZodEnum<{
            critical: "critical";
            info: "info";
            warning: "warning";
        }>;
        items: z.ZodArray<z.ZodString>;
    }, z.core.$strip>>;
}, z.core.$strip>;
type StoredLighthouseMetrics = z.infer<typeof storedLighthouseMetricsSchema>;
export type StoredLighthouseIssue = z.infer<typeof storedLighthouseIssueSchema>;
export type StoredLighthousePayload = z.infer<typeof storedLighthousePayloadSchema>;
export declare function scoreToPercent(score: number | null | undefined): number | null;
export declare function buildStoredLighthouseIssues(input: {
    audits: Record<string, RawLighthouseAudit>;
    categories: Record<string, RawLighthouseCategory>;
}): {
    hasIssueDetails: boolean;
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
};
export declare function buildStoredLighthouseMetrics(input: {
    audits: Record<string, RawLighthouseAudit>;
}): StoredLighthouseMetrics;
export {};
