import { type BacklinksScopeWithLegacy } from "@/types/schemas/backlinks";
import { type ResearchScope } from "@/shared/researchScope";
type NormalizedBacklinkTarget = {
    apiTarget: string;
    displayTarget: string;
    scope: ResearchScope;
    /** DataForSEO `include_subdomains`; ignored by the API for page targets. */
    includeSubdomains: boolean;
    /**
     * Subfolder scope only: the normalized path driving the url_to/url prefix
     * filters (the API itself has no prefix targeting). `""` for other scopes.
     */
    path: string;
};
type NormalizeBacklinksTargetOptions = {
    scope?: BacklinksScopeWithLegacy;
};
/**
 * Backlinks-flavored wrapper over the shared research-target parser. The
 * backlinks-specific rules: an exact-URL target is sent as an absolute URL
 * (preserving an explicit http:// scheme, since url matching is exact) and
 * rejects query strings/fragments instead of silently stripping them.
 */
export declare function normalizeBacklinksTarget(input: string, options?: NormalizeBacklinksTargetOptions): NormalizedBacklinkTarget;
export {};
