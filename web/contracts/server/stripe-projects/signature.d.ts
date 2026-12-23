export declare function verifyStripeRequest(args: {
    request: Request;
    body: Uint8Array<ArrayBuffer>;
    signingSecret: string | undefined;
    apiKey: string | undefined;
    apiBaseUrl: string;
}): Promise<boolean>;
