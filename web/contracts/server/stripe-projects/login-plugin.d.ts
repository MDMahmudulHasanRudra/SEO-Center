import { z } from "zod";
export declare const loginLinkSchema: z.ZodObject<{
    userId: z.ZodString;
    organizationId: z.ZodString;
    path: z.ZodString;
}, z.core.$strip>;
export declare function loginLinkIdentifier(token: string): Promise<string>;
export declare function stripeProjectsLoginPlugin(): {
    id: "stripe-projects-login";
    endpoints: {
        stripeProjectsLogin: import("better-auth").StrictEndpoint<"/stripe-projects/login", {
            method: "POST";
            body: z.ZodObject<{
                token: z.ZodString;
            }, z.core.$strip>;
        }, {
            path: string;
        }>;
    };
};
