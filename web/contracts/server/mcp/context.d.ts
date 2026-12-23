import type { ServerContext } from "@modelcontextprotocol/server";
import { z } from "zod";
import type { BillingCustomerContext } from "@/server/billing/subscription";
export type ToolAuthContext = {
    userId: string;
    userEmail: string;
    organizationId: string;
    role: string;
    scopes: string[];
    clientId: string | null;
    baseUrl: string;
    clientLabel?: string;
    source?: "agent";
};
export type ToolContext = {
    auth: ToolAuthContext;
};
export declare const MCP_AUTH_CONTEXT_PROP = "openSeoAuth";
export declare const MCP_ROUTE = "/mcp";
export declare function isRetiredGrant(props: unknown): boolean;
declare const applicationAuthContextSchema: z.ZodObject<{
    userId: z.ZodString;
    userEmail: z.ZodString;
    organizationId: z.ZodString;
    role: z.ZodOptional<z.ZodString>;
    baseUrl: z.ZodString;
    clientId: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    scopes: z.ZodOptional<z.ZodArray<z.ZodString>>;
    userAgent: z.ZodOptional<z.ZodString>;
}, z.core.$strip>;
type ApplicationAuthContext = z.infer<typeof applicationAuthContextSchema>;
export declare const workersOAuthMcpPropsSchema: z.ZodObject<{
    openSeoAuth: z.ZodObject<{
        userId: z.ZodString;
        userEmail: z.ZodString;
        organizationId: z.ZodString;
        role: z.ZodOptional<z.ZodString>;
        baseUrl: z.ZodString;
        clientId: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        scopes: z.ZodOptional<z.ZodArray<z.ZodString>>;
        userAgent: z.ZodOptional<z.ZodString>;
    }, z.core.$strip>;
}, z.core.$strip>;
export declare const hostedWorkersOAuthMcpPropsSchema: z.ZodObject<{
    openSeoAuth: z.ZodObject<{
        userId: z.ZodString;
        userEmail: z.ZodString;
        organizationId: z.ZodString;
        role: z.ZodOptional<z.ZodString>;
        baseUrl: z.ZodString;
        userAgent: z.ZodOptional<z.ZodString>;
        clientId: z.ZodString;
        scopes: z.ZodArray<z.ZodString>;
    }, z.core.$strip>;
}, z.core.$strip>;
export type McpProps = z.infer<typeof workersOAuthMcpPropsSchema>;
export declare function createWorkersOAuthMcpProps(context: ApplicationAuthContext): McpProps;
type ToolCallContext = Pick<ServerContext, "http"> & Partial<Pick<ServerContext, "mcpReq">>;
export declare function isHostedMcpClient(auth: Pick<ToolAuthContext, "clientId">): boolean;
export declare function createMcpToolContext(context: ToolCallContext, props: McpProps): ToolContext;
export declare function buildBillingCustomer(auth: Pick<ToolAuthContext, "userId" | "userEmail" | "organizationId">, projectId: string): BillingCustomerContext;
export declare function buildProjectMeta(context: {
    baseUrl: string;
}, projectId: string, path?: string, params?: Record<string, string | number | undefined>): {
    projectId: string;
    url: string | undefined;
};
/**
 * Ends a tool's text with a link to its result in the app, for a result the
 * project keeps (saved keywords, an audit, a tracker's checks), so the user can
 * open it there. Only hosted MCP clients get this link.
 * utm_content tells these visits apart from the agent's other links in.
 */
export declare function withSavedResultLink(text: string, context: {
    auth: Pick<ToolAuthContext, "clientId">;
    baseUrl: string;
}, path: string): string;
export {};
