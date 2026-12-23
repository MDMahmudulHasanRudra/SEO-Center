import { type DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
type BusinessListingItem = Record<string, unknown>;
/**
 * Location + language for the Google business_data endpoints. They accept
 * either a coordinate ("lat,lng,radius" in meters) or a location code, never
 * both, so the coordinate wins when present.
 */
type BusinessLocationInput = {
    locationCoordinate?: string;
    locationCode?: number;
    languageCode: string;
};
export declare function fetchBusinessListingsSearch(input: {
    categories?: string[];
    title?: string;
    locationCoordinate: string;
    isClaimed?: boolean;
    filters?: unknown[];
    orderBy?: string[];
    limit: number;
    offset?: number;
}): Promise<DataforseoApiResponse<BusinessListingItem[]>>;
export declare function fetchQuestionsAnswers(input: {
    keyword: string;
    locationCoordinate: string;
    languageCode: string;
    depth: number;
}): Promise<DataforseoApiResponse<Record<string, unknown>[]>>;
export declare function fetchMyBusinessInfo(input: {
    keyword: string;
} & BusinessLocationInput): Promise<DataforseoApiResponse<Record<string, unknown> | null>>;
export type BusinessTaskEndpoint = "reviews" | "extended_reviews" | "my_business_updates";
type BusinessIdentifierInput = {
    keyword?: string;
    cid?: string;
    placeId?: string;
};
export declare function postGoogleReviewsTask(input: BusinessIdentifierInput & BusinessLocationInput & {
    depth: number;
    /** Only the regular reviews endpoint supports sorting. */
    sortBy?: string;
    /** Collect reviews Google surfaces from other sites (Yelp, Tripadvisor). */
    includeOtherSources: boolean;
}): Promise<DataforseoApiResponse<string>>;
export declare function postMyBusinessUpdatesTask(input: {
    keyword: string;
    depth: number;
} & BusinessLocationInput): Promise<DataforseoApiResponse<string>>;
export type BusinessTaskOutcome = {
    status: "pending" | "completed";
    /** The first `result` entry once the task completed; null when empty. */
    result: Record<string, unknown> | null;
};
/**
 * Collects one queued business_data task. Deliberately not metered and not
 * wrapped in the billing envelope: collection is free (the task was charged at
 * task_post), so routing it through the metering seam would charge twice.
 */
export declare function fetchBusinessDataTaskResult(input: {
    endpoint: BusinessTaskEndpoint;
    taskId: string;
}): Promise<BusinessTaskOutcome>;
type BusinessCategoryRow = {
    category: string;
    businessCount: number | null;
};
/** Top Business Listings categories by business count. Free at DataForSEO. */
export declare function fetchBusinessListingsCategories(): Promise<DataforseoApiResponse<BusinessCategoryRow[]>>;
export {};
