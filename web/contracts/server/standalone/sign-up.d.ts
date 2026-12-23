export declare function isFirstAccountOpen(): Promise<boolean>;
export declare function isStandaloneSignUpOpen(email: string | undefined): Promise<boolean>;
export declare function assertStandaloneSignUpOpen(headers: Headers | undefined, body: unknown): Promise<void>;
