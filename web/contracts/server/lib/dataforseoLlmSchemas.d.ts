import { z } from "zod";
export declare const llmResponseResultSchema: z.ZodObject<{
    model_name: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    output_tokens: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    web_search: z.ZodOptional<z.ZodNullable<z.ZodBoolean>>;
    items: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
        type: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        sections: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
            type: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            text: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            annotations: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodObject<{
                type: z.ZodOptional<z.ZodNullable<z.ZodString>>;
                title: z.ZodOptional<z.ZodNullable<z.ZodString>>;
                url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            }, z.core.$loose>>>>;
        }, z.core.$loose>>>>;
    }, z.core.$loose>>>>;
    fan_out_queries: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodString>>>;
}, z.core.$loose>;
export type LlmResponseResult = z.infer<typeof llmResponseResultSchema>;
