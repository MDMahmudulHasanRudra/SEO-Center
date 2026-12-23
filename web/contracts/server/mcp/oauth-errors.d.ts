export declare function handleOAuthError(error: {
    code: string;
    description: string;
    status: number;
    headers: Record<string, string>;
    internal: {
        category: string;
        reason: string;
    };
}): Response | undefined;
