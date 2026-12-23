import type { AiEngine, AiModelApiEngine } from "@/shared/ai-visibility";
export declare const CLORO_USD_PER_CREDIT = 0.00031;
export declare function cloroAiUsd(engine: Exclude<AiEngine, AiModelApiEngine>, mode: "live" | "queued"): number;
