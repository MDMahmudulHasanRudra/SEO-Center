/**
 * Fetch a user-supplied URL. On Workers the `global_fetch_strictly_public`
 * compatibility flag already refuses private and reserved addresses, so this
 * is plain `fetch`. The standalone Docker edition has no such guarantee and
 * sets CRAWL_GATEWAY_URL instead: the request then goes through its
 * DNS-pinning gateway (scripts/celld/runtime/crawl-gateway.mjs), so a target
 * cannot rebind to an internal address between resolution and connect.
 * Callers follow redirects themselves, re-validating each hop and sending it
 * back through here, so the gateway request is always manual.
 */
export declare function publicFetch(input: string | URL, init?: RequestInit): Promise<Response>;
