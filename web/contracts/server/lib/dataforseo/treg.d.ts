/**
 * A fetch that takes DataForSEO URLs and serves them through treg, sent with
 * `tregFetch`, which puts a treg token on the call: the deployment's own, or
 * on an Every App gateway the gateway's. treg's own refusals (a bad token, an
 * empty balance, a path it doesn't serve) come back as OpenSEO errors;
 * DataForSEO's answers pass through unchanged.
 */
export declare function createTregDataforseoFetch(tregFetch: typeof fetch): typeof fetch;
