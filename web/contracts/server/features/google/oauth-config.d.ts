type GoogleOAuthClientConfig = {
    clientId: string;
    clientSecret: string;
};
export declare function getGoogleOAuthClientConfig(): Promise<GoogleOAuthClientConfig | null>;
/** Search Console and Analytics need a Google OAuth client plus the secret
 *  that encrypts stored tokens. Hosted deployments always have both. */
export declare function hasGoogleOAuthConfig(config?: GoogleOAuthClientConfig | null): Promise<boolean>;
export {};
