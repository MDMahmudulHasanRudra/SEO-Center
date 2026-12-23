/**
 * Who holds the Google OAuth client that Search Console and Analytics use.
 *
 * - `own_client`: OpenSEO's own (GOOGLE_CLIENT_ID and GOOGLE_CLIENT_SECRET),
 *   on app.openseo.so and every self-host mode.
 * - `gateway`: the Every App gateway (AUTH_MODE=everyapp). The gateway
 *   holds the Google client and each member's connection (gatewayGoogle.ts);
 *   OpenSEO keeps no Google client, secret or token, its own connect flow
 *   and callbacks are off, and every Google call goes through the gateway.
 */
type GoogleAccessMode = "own_client" | "gateway";
export declare function getGoogleAccessMode(): Promise<GoogleAccessMode>;
/**
 * Whether the gateway offers Google to this app: OpenSEO lists
 * `google-workspace` and the gateway holds a Google client. Whether this
 * member has connected is `getGatewayGoogleStatus().connected`.
 */
export declare function isGatewayGoogleAvailable(): Promise<boolean>;
/** OpenSEO's own OAuth callback routes: absent where the gateway holds Google. */
export declare function ownGoogleCallbackDisabled(): Promise<boolean>;
export {};
