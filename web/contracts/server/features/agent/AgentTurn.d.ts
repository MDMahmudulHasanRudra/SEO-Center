import { DurableObject } from "cloudflare:workers";
import { streamTurn } from "./AgentService";
export declare class AgentTurn extends DurableObject<Env> {
    start(...args: Parameters<typeof streamTurn>): Promise<Response>;
}
