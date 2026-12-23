import { DurableObject } from "cloudflare:workers";
export declare class RetiredChatStorage extends DurableObject {
    destroyForErasure(): Promise<void>;
}
