export declare const SECRET = "whsec_test_secret";
export declare function sign(body: string, secret?: string): string;
export declare function stripeCaller(handler: () => (request: Request) => Promise<Response>): {
    call: (path: string, options?: {
        method?: string;
        body?: string;
        bearer?: string;
        signature?: string | null;
        form?: boolean;
        headers?: Record<string, string>;
    }) => Promise<Response>;
    accountRequest: (overrides?: Record<string, unknown>) => Promise<Response>;
    codeFor: (overrides?: Record<string, unknown>) => Promise<string>;
    exchange: (form: Record<string, string>, signed?: boolean) => Promise<Response>;
    accessToken: (overrides?: Record<string, unknown>) => Promise<{
        access_token: string;
        refresh_token: string;
    }>;
};
