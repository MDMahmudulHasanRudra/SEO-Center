import { z } from "zod";
export declare function objectSchema(schema: z.ZodType | z.ZodRawShape): z.ZodType<unknown, unknown, z.core.$ZodTypeInternals<unknown, unknown>>;
export declare const looseObjectOutputSchema: z.ZodObject<{}, z.core.$loose>;
export declare const backlinksProfileOutputSchema: z.ZodObject<{
    rows: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
    totalCount: z.ZodNullable<z.ZodNumber>;
    hasMore: z.ZodBoolean;
    page: z.ZodNumber;
    pageSize: z.ZodNumber;
    fetchedAt: z.ZodOptional<z.ZodString>;
}, z.core.$loose>;
export declare const optionalMetaOutputSchema: {
    readonly meta: z.ZodOptional<z.ZodObject<{
        url: z.ZodOptional<z.ZodString>;
        projectId: z.ZodOptional<z.ZodString>;
        runId: z.ZodOptional<z.ZodString>;
        creditsCharged: z.ZodOptional<z.ZodNumber>;
        creditsRemaining: z.ZodOptional<z.ZodNumber>;
    }, z.core.$loose>>;
};
