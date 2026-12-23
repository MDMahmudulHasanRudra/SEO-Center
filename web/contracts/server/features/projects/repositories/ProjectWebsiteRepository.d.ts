import type { SaveProjectWebsiteSetup } from "@/types/schemas/projectWebsite";
import type { ContextAuthor } from "@/types/schemas/projectContext";
import { type ConfigurationRows } from "@/server/features/ai-visibility/repositories/aiVisibilityConfigurationRepository";
export declare function saveWebsiteSetup(organizationId: string, input: SaveProjectWebsiteSetup, brandName: string | null, author: ContextAuthor, tracking: ConfigurationRows | null): Promise<void>;
