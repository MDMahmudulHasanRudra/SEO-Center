type TurnstileAuthEnv = {
    AUTH_MODE?: string;
    TURNSTILE_SECRET_KEY?: string;
    TURNSTILE_SITE_KEY?: string;
};
export declare function getHostedTurnstileSecretKey(env: TurnstileAuthEnv): string | undefined;
export declare function hasHostedTurnstileConfig(env: TurnstileAuthEnv): boolean;
export {};
