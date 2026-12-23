import type { AiTrend } from "@/shared/ai-visibility";
import { type AiTrendBreakdownInput, type AiTrendInput } from "@/types/schemas/ai-visibility";
/** Anchor the export to the period already on screen, even if the page has been open a while. */
export declare function loadAiTrendBreakdown({ projectId, days, end, }: AiTrendBreakdownInput): Promise<{
    brands: {
        domain: string;
        own: boolean;
        answers: number;
        mentions: number;
        citations: number;
        share: number | null;
    }[];
    pages: {
        url: string;
        answers: number;
        prompts: number;
    }[];
}>;
/**
 * Compares the latest `days` with the `days` before on neutral prompts from
 * finished runs from every trigger. Each period rate is the mean of cell
 * rates over cells collected in both periods.
 */
export declare function loadAiTrend(input: AiTrendInput): Promise<AiTrend>;
