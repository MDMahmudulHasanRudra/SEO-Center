import { type EmbedWidget } from "@/shared/embeds";
export declare function renderEmbedPage(token: string, requested: EmbedWidget[] | undefined): Promise<Response>;
export declare function runEmbedCall(token: string, request: Request): Promise<Response>;
