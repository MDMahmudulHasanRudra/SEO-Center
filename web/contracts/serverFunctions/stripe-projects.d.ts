import { z } from "zod";
export declare const getStripeProjectsLoginAccount: import("@tanstack/react-start").RequiredFetcher<undefined, z.ZodObject<{
    token: z.ZodString;
}, z.core.$strip>, Promise<{
    email: string;
} | null>>;
