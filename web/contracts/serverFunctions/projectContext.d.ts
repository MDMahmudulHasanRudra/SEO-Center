import { z } from "zod";
export declare const getProjectContext: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
    userId: string;
    userEmail: string;
    emailVerified: boolean;
    organizationId: string;
    role: string;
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
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
}, z.core.$strip>, Promise<{
    brandName: string | null;
    sections: {
        key: import("@/types/schemas/projectContext").ProjectContextSectionKey;
        content: string;
        updatedAt: string;
        updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
    }[];
    missingSections: import("@/types/schemas/projectContext").ProjectContextSectionKey[];
    customSections: {
        slug: string;
        title: string | null;
        content: string;
        updatedAt: string;
        updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
    }[];
    competitors: {
        id: string;
        domain: string;
        name: string | null;
        notes: string | null;
        updatedAt: string;
        updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
    }[];
    keyPages: {
        id: string;
        url: string;
        role: import("@/types/schemas/projectContext").KeyPageRole;
        topic: string | null;
        notes: string | null;
        updatedAt: string;
        updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
    }[];
    researchLog: {
        id: string;
        entryDate: string;
        summary: string;
        createdBy: import("@/types/schemas/projectContext").ContextAuthor;
    }[];
    reportTemplates: {
        name: string;
        description: string;
    }[];
}>>;
export declare const saveProjectGoal: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
    userId: string;
    userEmail: string;
    emailVerified: boolean;
    organizationId: string;
    role: string;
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
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    goal: z.ZodString;
}, z.core.$strip>, Promise<void>>;
export declare const updateProjectContext: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
    userId: string;
    userEmail: string;
    emailVerified: boolean;
    organizationId: string;
    role: string;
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
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    updates: z.ZodArray<z.ZodUnion<readonly [z.ZodObject<{
        brandName: z.ZodString;
    }, z.core.$strict>, z.ZodObject<{
        section: z.ZodEnum<{
            business_overview: "business_overview";
            current_goal: "current_goal";
            positioning: "positioning";
            writing_preferences: "writing_preferences";
        }>;
        content: z.ZodString;
    }, z.core.$strict>, z.ZodObject<{
        customSection: z.ZodString;
        title: z.ZodOptional<z.ZodString>;
        content: z.ZodString;
    }, z.core.$strict>, z.ZodObject<{
        deleteCustomSection: z.ZodString;
    }, z.core.$strict>, z.ZodObject<{
        addCompetitors: z.ZodArray<z.ZodObject<{
            domain: z.ZodString;
            name: z.ZodOptional<z.ZodString>;
            notes: z.ZodOptional<z.ZodString>;
        }, z.core.$strip>>;
    }, z.core.$strict>, z.ZodObject<{
        removeCompetitors: z.ZodArray<z.ZodString>;
    }, z.core.$strict>, z.ZodObject<{
        addKeyPages: z.ZodArray<z.ZodObject<{
            url: z.ZodString;
            role: z.ZodOptional<z.ZodEnum<{
                hub: "hub";
                money: "money";
                other: "other";
                spoke: "spoke";
            }>>;
            topic: z.ZodOptional<z.ZodString>;
            notes: z.ZodOptional<z.ZodString>;
        }, z.core.$strip>>;
    }, z.core.$strict>, z.ZodObject<{
        removeKeyPages: z.ZodArray<z.ZodString>;
    }, z.core.$strict>, z.ZodObject<{
        removeResearchLog: z.ZodArray<z.ZodString>;
    }, z.core.$strict>, z.ZodObject<{
        appendResearchLog: z.ZodObject<{
            summary: z.ZodString;
        }, z.core.$strip>;
    }, z.core.$strict>]>>;
}, z.core.$strip>, Promise<{
    brandName: string | null;
    sections: {
        key: import("@/types/schemas/projectContext").ProjectContextSectionKey;
        content: string;
        updatedAt: string;
        updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
    }[];
    missingSections: import("@/types/schemas/projectContext").ProjectContextSectionKey[];
    customSections: {
        slug: string;
        title: string | null;
        content: string;
        updatedAt: string;
        updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
    }[];
    competitors: {
        id: string;
        domain: string;
        name: string | null;
        notes: string | null;
        updatedAt: string;
        updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
    }[];
    keyPages: {
        id: string;
        url: string;
        role: import("@/types/schemas/projectContext").KeyPageRole;
        topic: string | null;
        notes: string | null;
        updatedAt: string;
        updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
    }[];
    researchLog: {
        id: string;
        entryDate: string;
        summary: string;
        createdBy: import("@/types/schemas/projectContext").ContextAuthor;
    }[];
    reportTemplates: {
        name: string;
        description: string;
    }[];
}>>;
