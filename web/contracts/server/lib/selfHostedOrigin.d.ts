/**
 * The origin of a self-hosted analytics instance a person entered, after the
 * same SSRF screen as any user-supplied URL, and its DNS must answer with
 * public addresses only: a lookup that fails or finds nothing refuses it,
 * since the API key would go there. It must be https, because the key
 * travels as a header. Screen it again before every request, since its DNS
 * can change after the connection is saved, send with publicFetch, and never
 * follow redirects. Returns an origin with no trailing slash.
 */
export declare function screenSelfHostedOrigin(input: string, providerName: string): Promise<string>;
