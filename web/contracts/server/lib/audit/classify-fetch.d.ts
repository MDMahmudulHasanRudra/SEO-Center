import type { PageFetchClass } from "@/shared/audit-fetch-class";
export declare function classifyFetch(statusCode: number, mitigated: boolean, bodySnippet: string): PageFetchClass;
