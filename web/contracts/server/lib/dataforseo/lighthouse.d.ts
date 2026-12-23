import { type DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
import { type LighthouseStrategy } from "@/server/lib/dataforseoLighthousePayload";
import type { StoredLighthousePayload } from "@/server/lib/lighthouseStoredPayload";
export declare function fetchLighthouseResult(input: {
    url: string;
    strategy: LighthouseStrategy;
}): Promise<DataforseoApiResponse<StoredLighthousePayload>>;
