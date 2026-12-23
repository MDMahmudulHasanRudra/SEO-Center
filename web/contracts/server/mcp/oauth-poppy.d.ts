export declare function supportsCimdRuntime(): boolean;
export declare function handlePoppyOAuthDiscoveryRequest(request: Request, hostedBaseUrl: string): Response | null;
export declare function inspectTokenClientAssertion(request: Request, expectedIssuer: string): Promise<{
    request: Request;
} | {
    response: Response;
}>;
export declare function withPoppyProtectedResources(response: Response, hostedBaseUrl: string): Promise<Response>;
