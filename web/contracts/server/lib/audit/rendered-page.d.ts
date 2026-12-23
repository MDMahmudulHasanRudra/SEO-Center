import type { BrowserRun } from "@cloudflare/workers-types";
import { type RenderUsage } from "@/shared/audit-rendering";
type RenderOptions = {
    browser?: Pick<BrowserRun, "quickAction">;
    contextFetch?: typeof fetch | null;
    /** Logged with each attempt; reads outside an audit have none. */
    auditId?: string;
    usage: RenderUsage;
};
/** The rendered HTML, with the origin's status when the renderer reports it. */
export type RenderedPage = {
    html: string;
    status: number | null;
};
/**
 * Cloudflare Browser Run first, because it costs a fraction of Context. Context
 * renders only the pages Cloudflare could not: a failure, a bot challenge, or
 * an origin error.
 */
declare function renderPage(url: string, options: RenderOptions): Promise<RenderedPage>;
export declare const RenderedPageService: {
    readonly renderPage: typeof renderPage;
};
export {};
