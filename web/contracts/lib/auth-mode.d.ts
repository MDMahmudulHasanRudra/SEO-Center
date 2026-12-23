export declare const AUTH_MODES: readonly ["cloudflare_access", "local_noauth", "hosted", "password", "everyapp"];
type AuthMode = (typeof AUTH_MODES)[number];
export declare function getAuthMode(value: string | null | undefined): AuthMode;
export declare function isHostedAuthMode(value: string | null | undefined): boolean;
export declare function usesBetterAuth(value: string | null | undefined): boolean;
declare global {
    var __OPENSEO_AUTH_MODE__: string | undefined;
}
export declare function setRuntimeAuthMode(value: string | undefined): void;
export declare function getClientAuthMode(): "cloudflare_access" | "everyapp" | "hosted" | "local_noauth" | "password";
export declare function runtimeAuthModeScript(): string;
export declare function isEveryAppAuthMode(value: string | null | undefined): boolean;
export declare function isHostedClientAuthMode(): boolean;
export declare function usesBetterAuthClient(): boolean;
export declare function isEveryAppClientAuthMode(): boolean;
export declare function isEmailVerificationBypassed(): boolean;
export {};
