import { z } from "zod";
declare function listMcpConnections(userId: string): Promise<({
    kind: "oauth";
    id: string;
    clientName: string;
    webChat: "chatgpt" | "claude" | null;
    createdAt: number;
    organizationId: string | null;
} | {
    kind: "stripe";
    id: string;
    clientName: string;
    webChat: null;
    createdAt: number;
    organizationId: string;
    stripeAccountId: string;
})[]>;
declare function getConnectedAgent({ userId, organizationId }: {
    userId: string;
    organizationId: string;
}, headers: Headers): Promise<{
    webChat: "chatgpt" | "claude" | null;
} | null>;
export declare const revokeMcpConnectionSchema: z.ZodDiscriminatedUnion<[z.ZodObject<{
    kind: z.ZodLiteral<"oauth">;
    grantId: z.ZodString;
}, z.core.$strip>, z.ZodObject<{
    kind: z.ZodLiteral<"stripe">;
    organizationId: z.ZodString;
    stripeAccountId: z.ZodString;
}, z.core.$strip>], "kind">;
declare function revokeMcpConnection(userId: string, input: z.infer<typeof revokeMcpConnectionSchema>): Promise<void>;
export declare const McpConnectionsService: {
    getConnectedAgent: typeof getConnectedAgent;
    listMcpConnections: typeof listMcpConnections;
    revokeMcpConnection: typeof revokeMcpConnection;
};
export {};
