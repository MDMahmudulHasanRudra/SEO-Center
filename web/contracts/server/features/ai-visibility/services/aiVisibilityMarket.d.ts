import { type AiEngine } from "@/shared/ai-visibility";
import type { AiTrackerPatch } from "@/types/schemas/ai-visibility";
import type { ConfigurationRows } from "../repositories/AiVisibilityRepository";
/** Resolve and validate the tracker's market after its engines are set. */
export declare function applyMarket(rows: ConfigurationRows, patch: AiTrackerPatch, created: boolean, engines: AiEngine[]): void;
