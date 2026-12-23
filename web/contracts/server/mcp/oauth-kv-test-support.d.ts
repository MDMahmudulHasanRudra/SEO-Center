export declare function createKvFake(): {
    get(key: string, type?: unknown): Promise<any>;
    put(key: string, value: string, options?: {
        expiration?: number;
        expirationTtl?: number;
        metadata?: unknown;
    }): Promise<void>;
    delete(key: string): Promise<void>;
    list(options?: {
        prefix?: string;
        cursor?: string;
        limit?: number;
    }): Promise<{
        keys: {
            name: string;
            metadata: unknown;
            expiration: number | undefined;
        }[];
        list_complete: boolean;
        cursor: string;
    }>;
};
