import type { CreditFeature } from "@/shared/billing-credit-features";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import { type ResearchMeter, type SearchHold } from "@/server/billing/search";
import { fetchLocalSerp, type SerpTaskQuery } from "@/server/lib/dataforseo/serp";
import { fetchAiTrackingLiveAnswer, postAiTrackingTasks } from "@/server/lib/dataforseo/ai-tracking";
export declare function createDataforseoClient(customer: BillingCustomerContext): {
    readonly business: {
        readonly businessListings: (input: {
            categories?: string[];
            title?: string;
            locationCoordinate: string;
            isClaimed?: boolean;
            filters?: unknown[];
            orderBy?: string[];
            limit: number;
            offset?: number;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            [x: string]: unknown;
        }[]>;
        readonly questionsAnswers: (input: {
            keyword: string;
            locationCoordinate: string;
            languageCode: string;
            depth: number;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<Record<string, unknown>[]>;
        readonly myBusinessInfo: (input: {
            keyword: string;
        } & {
            locationCoordinate?: string;
            locationCode?: number;
            languageCode: string;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<Record<string, unknown> | null>;
        readonly reviewsTaskPost: (input: {
            keyword?: string;
            cid?: string;
            placeId?: string;
        } & {
            locationCoordinate?: string;
            locationCode?: number;
            languageCode: string;
        } & {
            depth: number;
            sortBy?: string;
            includeOtherSources: boolean;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<string>;
        readonly updatesTaskPost: (input: {
            keyword: string;
            depth: number;
        } & {
            locationCoordinate?: string;
            locationCode?: number;
            languageCode: string;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<string>;
    };
    readonly backlinks: {
        readonly summary: (input: {
            target: string;
            includeSubdomains?: boolean;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            [x: string]: unknown;
            target?: string | undefined;
            rank?: number | null | undefined;
            backlinks?: number | null | undefined;
            referring_pages?: number | null | undefined;
            referring_domains?: number | null | undefined;
            broken_backlinks?: number | null | undefined;
            broken_pages?: number | null | undefined;
            new_backlinks?: number | null | undefined;
            lost_backlinks?: number | null | undefined;
            new_reffering_domains?: number | null | undefined;
            lost_reffering_domains?: number | null | undefined;
            new_referring_domains?: number | null | undefined;
            lost_referring_domains?: number | null | undefined;
            backlinks_spam_score?: number | null | undefined;
            info?: {
                [x: string]: unknown;
                target_spam_score?: number | null | undefined;
            } | null | undefined;
        }>;
        readonly rows: (input: {
            target: string;
            includeSubdomains?: boolean;
        } & import("@/types/schemas/backlinks").BacklinksSpamFilterOptions & {
            limit?: number;
            offset?: number;
            orderBy?: string[];
            filters?: unknown[];
            mode?: string;
            status?: "live" | "lost" | "all";
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            items: {
                [x: string]: unknown;
                domain_from?: string | null | undefined;
                url_from?: string | null | undefined;
                url_to?: string | null | undefined;
                anchor?: string | null | undefined;
                item_type?: string | null | undefined;
                dofollow?: boolean | null | undefined;
                rank?: number | null | undefined;
                domain_from_rank?: number | null | undefined;
                page_from_rank?: number | null | undefined;
                backlinks_spam_score?: number | null | undefined;
                backlink_spam_score?: number | null | undefined;
                first_seen?: string | null | undefined;
                last_seen?: string | null | undefined;
                last_visited?: string | null | undefined;
                lost_date?: string | null | undefined;
                is_new?: boolean | null | undefined;
                is_lost?: boolean | null | undefined;
                is_broken?: boolean | null | undefined;
                links_count?: number | null | undefined;
                rel_attributes?: string[] | null | undefined;
                attributes?: string[] | null | undefined;
            }[];
            totalCount: number | null;
        }>;
        readonly referringDomains: (input: {
            target: string;
            includeSubdomains?: boolean;
        } & import("@/types/schemas/backlinks").BacklinksSpamFilterOptions & {
            limit?: number;
            offset?: number;
            orderBy?: string[];
            filters?: unknown[];
            mode?: string;
            status?: "live" | "lost" | "all";
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            items: {
                [x: string]: unknown;
                domain?: string | null | undefined;
                backlinks?: number | null | undefined;
                referring_pages?: number | null | undefined;
                rank?: number | null | undefined;
                first_seen?: string | null | undefined;
                broken_backlinks?: number | null | undefined;
                broken_pages?: number | null | undefined;
                backlinks_spam_score?: number | null | undefined;
                target_spam_score?: number | null | undefined;
            }[];
            totalCount: number | null;
        }>;
        readonly domainPages: (input: {
            target: string;
            includeSubdomains?: boolean;
        } & import("@/types/schemas/backlinks").BacklinksSpamFilterOptions & {
            limit?: number;
            offset?: number;
            orderBy?: string[];
            filters?: unknown[];
            mode?: string;
            status?: "live" | "lost" | "all";
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            items: {
                [x: string]: unknown;
                page?: string | null | undefined;
                url?: string | null | undefined;
                backlinks?: number | null | undefined;
                referring_domains?: number | null | undefined;
                rank?: number | null | undefined;
                broken_backlinks?: number | null | undefined;
            }[];
            totalCount: number | null;
        }>;
        readonly history: (input: {
            target: string;
            dateFrom: string;
            dateTo: string;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            [x: string]: unknown;
            date?: string | null | undefined;
            rank?: number | null | undefined;
            backlinks?: number | null | undefined;
            referring_domains?: number | null | undefined;
            new_backlinks?: number | null | undefined;
            lost_backlinks?: number | null | undefined;
            new_reffering_domains?: number | null | undefined;
            lost_reffering_domains?: number | null | undefined;
            new_referring_domains?: number | null | undefined;
            lost_referring_domains?: number | null | undefined;
        }[]>;
    };
    readonly keywords: {
        readonly related: (input: {
            keyword: string;
            locationCode: number;
            languageCode: string;
            limit: number;
            depth?: number;
            includeClickstreamData?: boolean;
            ignoreSynonyms?: boolean;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            [key: string]: unknown;
            keyword_data?: import("@/server/lib/dataforseo/labs").LabsKeywordDataItem | null;
        }[]>;
        readonly suggestions: (input: {
            keyword: string;
            locationCode: number;
            languageCode: string;
            limit: number;
            includeClickstreamData?: boolean;
            ignoreSynonyms?: boolean;
            filters?: unknown[];
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<import("@/server/lib/dataforseo/labs").LabsKeywordDataItem[]>;
        readonly ideas: (input: {
            keyword: string;
            locationCode: number;
            languageCode: string;
            limit: number;
            includeClickstreamData?: boolean;
            ignoreSynonyms?: boolean;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<import("@/server/lib/dataforseo/labs").LabsKeywordDataItem[]>;
        readonly adsIdeas: (input: {
            keyword: string;
            locationCode: number;
            languageCode: string;
            limit: number;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<import("@/server/lib/dataforseo/google-ads").AdsKeywordItem[]>;
        readonly adsSearchVolume: (input: {
            keywords: string[];
            locationCode: number;
            languageCode: string;
            locationName?: string;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<import("@/server/lib/dataforseo/google-ads").AdsKeywordItem[]>;
    };
    readonly domain: {
        readonly rankOverview: (input: {
            target: string;
            locationCode: number;
            languageCode: string;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            [key: string]: unknown;
            metrics?: {
                [key: string]: unknown;
                organic?: {
                    etv?: number | null;
                    count?: number | null;
                } | null;
            } | null;
        }[]>;
        readonly rankedKeywords: (input: {
            target: string;
            locationCode: number;
            languageCode: string;
            limit: number;
            offset?: number;
            orderBy?: string[];
            filters?: unknown[];
            itemTypes?: ("ai_overview_reference" | "featured_snippet" | "local_pack" | "organic" | "paid")[];
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            items: import("@/server/lib/dataforseo/labs").DomainRankedKeywordItem[];
            totalCount: number | null;
        }>;
        readonly relevantPages: (input: {
            target: string;
            locationCode: number;
            languageCode: string;
            limit: number;
            offset?: number;
            orderBy?: string[];
            filters?: unknown[];
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            items: import("@/server/lib/dataforseo/labs").RelevantPagesItem[];
            totalCount: number | null;
        }>;
    };
    readonly serp: {
        readonly taskPostBatch: (inputs: SerpTaskQuery[], onBilled?: (costUsd: number) => void) => Promise<PromiseSettledResult<string>[]>;
        readonly googleJobsTaskPost: (input: import("@/server/lib/dataforseo/serp").GoogleJobsQuery & {
            creditFeature?: CreditFeature;
        }) => Promise<string>;
        readonly rankCheckTaskPost: (input: import("@/server/lib/dataforseo/serp").RankCheckPostInput & {
            creditFeature?: CreditFeature;
        }) => Promise<import("@/server/lib/dataforseo/serp").PostedRankCheckTask[]>;
        readonly gotoUrls: (input: {
            gotoUrls: string[];
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<Map<string, string>>;
        readonly local: (input: {
            keyword: string;
            locationCoordinate?: string;
            locationName?: string;
            languageCode: string;
            searchType: "maps" | "local_finder";
            device: "desktop" | "mobile";
            depth: number;
            searchPlaces?: boolean;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<Record<string, unknown>[]>;
        readonly localBatch: (inputs: Parameters<typeof fetchLocalSerp>[0][]) => Promise<PromiseSettledResult<Record<string, unknown>[]>[]>;
        readonly localTaskPost: (input: {
            keyword: string;
            locationCoordinates: string[];
            languageCode: string;
            device: "desktop" | "mobile";
            depth: number;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<(string | null)[]>;
        readonly localRankCheckTaskPost: (input: {
            tasks: import("@/server/lib/dataforseo/serp").LocalRankCheckTaskInput[];
            languageCode: string;
            device: "desktop" | "mobile";
            depth: number;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<import("@/server/lib/dataforseo/serp").PostedLocalRankCheckTask[]>;
    };
    readonly labs: {
        readonly keywordOverview: (input: {
            keywords: string[];
            locationCode: number;
            languageCode: string;
            includeClickstreamData?: boolean;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<import("@/server/lib/dataforseo/labs").LabsKeywordDataItem[]>;
        readonly serpCompetitors: (input: {
            keywords: string[];
            locationCode: number;
            languageCode: string;
            itemTypes?: ("ai_overview_reference" | "featured_snippet" | "local_pack" | "organic" | "paid")[];
            includeSubdomains?: boolean;
            limit: number;
            offset?: number;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            [key: string]: unknown;
            domain?: string | null;
            avg_position?: number | null;
            median_position?: number | null;
            visibility?: number | null;
            etv?: number | null;
            keywords_count?: number | null;
        }[]>;
    };
    readonly lighthouse: {
        readonly live: (input: {
            url: string;
            strategy: import("../dataforseoLighthousePayload").LighthouseStrategy;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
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
        }>;
    };
    readonly aiSearch: {
        readonly llmResponse: (input: {
            retryConcurrency?: () => boolean;
            userPrompt: string;
            modelSlug: import("./llm-models").LlmResponseModelSlug;
            modelName: string;
            webSearch?: boolean;
            maxOutputTokens?: number;
            webSearchCountryCode?: string;
        } & {
            creditFeature?: CreditFeature;
        }) => Promise<{
            [x: string]: unknown;
            model_name?: string | null | undefined;
            output_tokens?: number | null | undefined;
            web_search?: boolean | null | undefined;
            items?: {
                [x: string]: unknown;
                type?: string | null | undefined;
                sections?: {
                    [x: string]: unknown;
                    type?: string | null | undefined;
                    text?: string | null | undefined;
                    annotations?: {
                        [x: string]: unknown;
                        type?: string | null | undefined;
                        title?: string | null | undefined;
                        url?: string | null | undefined;
                    }[] | null | undefined;
                }[] | null | undefined;
            }[] | null | undefined;
            fan_out_queries?: string[] | null | undefined;
        }>;
        readonly trackingTaskPost: (input: Parameters<typeof postAiTrackingTasks>[0] & {
            reservation?: SearchHold;
        }) => Promise<{
            tasks: import("@/server/lib/dataforseo/ai-tracking").PostedAiTrackingTask[];
            hold: SearchHold | null;
            postedCostUsd?: number;
        }>;
        readonly trackingLiveBatch: (inputs: Parameters<typeof fetchAiTrackingLiveAnswer>[0][], research?: ResearchMeter) => Promise<PromiseSettledResult<import("@/server/lib/dataforseo/ai-tracking").AiTrackingAnswer>[]>;
    };
};
