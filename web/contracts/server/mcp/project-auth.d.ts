import { type ToolContext } from "@/server/mcp/context";
type ProjectScopedArgs = {
    projectId: string;
};
declare function requireProjectAccess(toolContext: ToolContext, projectId: string): Promise<{
    auth: {
        userId: string;
        userEmail: string;
        organizationId: string;
        role: string;
        scopes: string[];
        clientId: string | null;
        clientLabel?: string;
        source?: "agent";
    };
    baseUrl: string;
    billing: import("../billing/subscription").BillingCustomerContext;
    project: {
        id: string;
        organizationId: string;
        name: string;
        brandName: string | null;
        domain: string | null;
        locationCode: number;
        languageCode: string;
        createdAt: string;
        archivedAt: string | null;
        aiResearchKeywords: string | null;
        indexnowKey: string | null;
        analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
    };
}>;
type McpProjectAuthContext = Awaited<ReturnType<typeof requireProjectAccess>>;
declare const projectAccess: unique symbol;
export type ProjectAuthorized = {
    [projectAccess]: true;
};
export declare function withMcpProjectAuth<TArgs extends ProjectScopedArgs, TResult>(handler: (args: TArgs, context: McpProjectAuthContext) => Promise<TResult> | TResult): {
    (args: TArgs, toolContext: ToolContext): Promise<TResult>;
    [projectAccess]: true;
};
export {};
