import { type ResearchScope, type ResearchTarget } from "@/shared/researchScope";
export declare function parseResearchTargetOrThrow(input: string, scope?: ResearchScope): ResearchTarget;
export declare function toRelativePath(url: string | null | undefined): string | null;
export declare function normalizeDomainInput(input: string, includeSubdomains: boolean): string;
