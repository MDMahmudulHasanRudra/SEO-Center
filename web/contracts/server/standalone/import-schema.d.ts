import { z } from "zod";
export declare const identifier: z.ZodString;
export declare const importRowsSchema: z.ZodObject<{
    table: z.ZodString;
    columns: z.ZodArray<z.ZodString>;
    rows: z.ZodArray<z.ZodArray<z.ZodUnion<readonly [z.ZodString, z.ZodNumber, z.ZodNull]>>>;
}, z.core.$strip>;
