/**
 * Refuses a hosted sign-up from a throwaway mail service. `path` is the
 * Better Auth route creating the user.
 */
export declare function assertSignUpEmailAccepted(email: string, path: string | undefined): Promise<void>;
