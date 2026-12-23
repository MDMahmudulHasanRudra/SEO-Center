export declare function getOptionalEnvValue(name: string): Promise<string | undefined>;
export declare function getRequiredEnvValue(name: string): Promise<string>;
export declare function isHostedServerAuthMode(): Promise<boolean>;
export declare function isEveryAppServerAuthMode(): Promise<boolean>;
export declare function usesBetterAuthServer(): Promise<boolean>;
export declare function getWorkersEnv(): Promise<Record<string, unknown> | null>;
