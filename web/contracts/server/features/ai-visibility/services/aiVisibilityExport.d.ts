import type { AiExportInput } from "@/types/schemas/ai-visibility";
/** `baseUrl` is the app's public origin; the link must work outside the app. */
export declare function exportAiData(input: AiExportInput, baseUrl: string): Promise<{
    url: string;
    expiresAt: string;
    format: "csv" | "json";
}>;
export declare function handleAiVisibilityDownload(request: Request): Promise<Response>;
