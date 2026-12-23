import { z } from "zod";
export declare const searchPeopleTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly query: z.ZodOptional<z.ZodString>;
            readonly mode: z.ZodOptional<z.ZodEnum<{
                fast: "fast";
                ultra: "ultra";
            }>>;
            readonly countries: z.ZodOptional<z.ZodArray<z.ZodString>>;
            readonly yearsOfExperienceMin: z.ZodOptional<z.ZodNumber>;
            readonly yearsOfExperienceMax: z.ZodOptional<z.ZodNumber>;
            readonly titles: z.ZodOptional<z.ZodArray<z.ZodString>>;
            readonly seniorities: z.ZodOptional<z.ZodArray<z.ZodEnum<{
                associate: "associate";
                director: "director";
                entry_level: "entry_level";
                executive: "executive";
                internship: "internship";
                mid_senior_level: "mid_senior_level";
            }>>>;
            readonly companyDomains: z.ZodOptional<z.ZodArray<z.ZodString>>;
            readonly excludedCompanyDomains: z.ZodOptional<z.ZodArray<z.ZodString>>;
            readonly skills: z.ZodOptional<z.ZodArray<z.ZodString>>;
            readonly cursor: z.ZodOptional<z.ZodString>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            people: z.ZodArray<z.ZodObject<{
                name: z.ZodNullable<z.ZodString>;
                title: z.ZodNullable<z.ZodString>;
                seniority: z.ZodNullable<z.ZodString>;
                companyName: z.ZodNullable<z.ZodString>;
                companyDomain: z.ZodNullable<z.ZodString>;
                location: z.ZodNullable<z.ZodString>;
                yearsOfExperience: z.ZodNullable<z.ZodNumber>;
                isFounder: z.ZodNullable<z.ZodBoolean>;
                profiles: z.ZodArray<z.ZodString>;
                skills: z.ZodArray<z.ZodString>;
                schools: z.ZodArray<z.ZodString>;
                description: z.ZodNullable<z.ZodString>;
                matchConfidence: z.ZodNullable<z.ZodNumber>;
            }, z.core.$loose>>;
            nextCursor: z.ZodNullable<z.ZodString>;
        }, z.core.$loose>;
        annotations: {
            readonly readOnlyHint: false;
            readonly openWorldHint: true;
            readonly destructiveHint: false;
        };
    };
    handler: {
        (args: {
            projectId: string;
            query?: string | undefined;
            mode?: "fast" | "ultra" | undefined;
            countries?: string[] | undefined;
            yearsOfExperienceMin?: number | undefined;
            yearsOfExperienceMax?: number | undefined;
            titles?: string[] | undefined;
            seniorities?: ("associate" | "director" | "entry_level" | "executive" | "internship" | "mid_senior_level")[] | undefined;
            companyDomains?: string[] | undefined;
            excludedCompanyDomains?: string[] | undefined;
            skills?: string[] | undefined;
            cursor?: string | undefined;
        }, toolContext: import("../context").ToolContext): Promise<{
            [x: string]: unknown;
            _meta?: {
                [x: string]: unknown;
                "io.modelcontextprotocol/serverInfo"?: {
                    version: string;
                    websiteUrl?: string | undefined;
                    description?: string | undefined;
                    icons?: {
                        src: string;
                        mimeType?: string | undefined;
                        sizes?: string[] | undefined;
                        theme?: "dark" | "light" | undefined;
                    }[] | undefined;
                    name: string;
                    title?: string | undefined;
                } | undefined;
            } | undefined;
            content: ({
                type: "text";
                text: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                type: "image";
                data: string;
                mimeType: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                type: "audio";
                data: string;
                mimeType: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                uri: string;
                description?: string | undefined;
                mimeType?: string | undefined;
                size?: number | undefined;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
                icons?: {
                    src: string;
                    mimeType?: string | undefined;
                    sizes?: string[] | undefined;
                    theme?: "dark" | "light" | undefined;
                }[] | undefined;
                name: string;
                title?: string | undefined;
                type: "resource_link";
            } | {
                type: "resource";
                resource: {
                    uri: string;
                    mimeType?: string | undefined;
                    _meta?: {
                        [x: string]: unknown;
                    } | undefined;
                    text: string;
                } | {
                    uri: string;
                    mimeType?: string | undefined;
                    _meta?: {
                        [x: string]: unknown;
                    } | undefined;
                    blob: string;
                };
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            })[];
            structuredContent?: unknown;
            isError?: boolean | undefined;
        } & {
            structuredContent: {
                people: {
                    name: string | null;
                    title: string | null;
                    seniority: string | null;
                    companyName: string | null;
                    companyDomain: string | null;
                    location: string | null;
                    yearsOfExperience: number | null;
                    isFounder: boolean | null;
                    profiles: string[];
                    skills: string[];
                    schools: string[];
                    description: string | null;
                    matchConfidence: number | null;
                }[];
                nextCursor: string | null;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
export declare const enrichPersonTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly socialUrls: z.ZodOptional<z.ZodArray<z.ZodString>>;
            readonly email: z.ZodOptional<z.ZodString>;
            readonly firstName: z.ZodOptional<z.ZodString>;
            readonly lastName: z.ZodOptional<z.ZodString>;
            readonly companyName: z.ZodOptional<z.ZodString>;
            readonly companyDomain: z.ZodOptional<z.ZodString>;
            readonly city: z.ZodOptional<z.ZodString>;
            readonly region: z.ZodOptional<z.ZodString>;
            readonly country: z.ZodOptional<z.ZodString>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            found: z.ZodBoolean;
            partial: z.ZodBoolean;
            score: z.ZodNullable<z.ZodNumber>;
            person: z.ZodNullable<z.ZodObject<{
                name: z.ZodNullable<z.ZodString>;
                email: z.ZodNullable<z.ZodString>;
                bio: z.ZodNullable<z.ZodString>;
                location: z.ZodNullable<z.ZodString>;
                currentRole: z.ZodNullable<z.ZodObject<{
                    title: z.ZodNullable<z.ZodString>;
                    companyName: z.ZodNullable<z.ZodString>;
                    companyDomain: z.ZodNullable<z.ZodString>;
                    location: z.ZodNullable<z.ZodString>;
                    startYear: z.ZodNullable<z.ZodNumber>;
                    endYear: z.ZodNullable<z.ZodNumber>;
                }, z.core.$loose>>;
                socialUrls: z.ZodArray<z.ZodString>;
                websiteUrls: z.ZodArray<z.ZodString>;
                experience: z.ZodArray<z.ZodObject<{
                    title: z.ZodNullable<z.ZodString>;
                    companyName: z.ZodNullable<z.ZodString>;
                    companyDomain: z.ZodNullable<z.ZodString>;
                    location: z.ZodNullable<z.ZodString>;
                    startYear: z.ZodNullable<z.ZodNumber>;
                    endYear: z.ZodNullable<z.ZodNumber>;
                }, z.core.$loose>>;
                education: z.ZodArray<z.ZodObject<{
                    school: z.ZodNullable<z.ZodString>;
                    degree: z.ZodNullable<z.ZodString>;
                    fieldOfStudy: z.ZodNullable<z.ZodString>;
                }, z.core.$loose>>;
                skills: z.ZodArray<z.ZodString>;
            }, z.core.$loose>>;
        }, z.core.$loose>;
        annotations: {
            readonly readOnlyHint: false;
            readonly openWorldHint: true;
            readonly destructiveHint: false;
        };
    };
    handler: {
        (args: {
            projectId: string;
            socialUrls?: string[] | undefined;
            email?: string | undefined;
            firstName?: string | undefined;
            lastName?: string | undefined;
            companyName?: string | undefined;
            companyDomain?: string | undefined;
            city?: string | undefined;
            region?: string | undefined;
            country?: string | undefined;
        }, toolContext: import("../context").ToolContext): Promise<({
            [x: string]: unknown;
            _meta?: {
                [x: string]: unknown;
                "io.modelcontextprotocol/serverInfo"?: {
                    version: string;
                    websiteUrl?: string | undefined;
                    description?: string | undefined;
                    icons?: {
                        src: string;
                        mimeType?: string | undefined;
                        sizes?: string[] | undefined;
                        theme?: "dark" | "light" | undefined;
                    }[] | undefined;
                    name: string;
                    title?: string | undefined;
                } | undefined;
            } | undefined;
            content: ({
                type: "text";
                text: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                type: "image";
                data: string;
                mimeType: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                type: "audio";
                data: string;
                mimeType: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                uri: string;
                description?: string | undefined;
                mimeType?: string | undefined;
                size?: number | undefined;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
                icons?: {
                    src: string;
                    mimeType?: string | undefined;
                    sizes?: string[] | undefined;
                    theme?: "dark" | "light" | undefined;
                }[] | undefined;
                name: string;
                title?: string | undefined;
                type: "resource_link";
            } | {
                type: "resource";
                resource: {
                    uri: string;
                    mimeType?: string | undefined;
                    _meta?: {
                        [x: string]: unknown;
                    } | undefined;
                    text: string;
                } | {
                    uri: string;
                    mimeType?: string | undefined;
                    _meta?: {
                        [x: string]: unknown;
                    } | undefined;
                    blob: string;
                };
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            })[];
            structuredContent?: unknown;
            isError?: boolean | undefined;
        } & {
            structuredContent: {
                found: false;
                partial: boolean;
                score: null;
                person: null;
            } & {
                meta?: Record<string, unknown>;
            };
        }) | ({
            [x: string]: unknown;
            _meta?: {
                [x: string]: unknown;
                "io.modelcontextprotocol/serverInfo"?: {
                    version: string;
                    websiteUrl?: string | undefined;
                    description?: string | undefined;
                    icons?: {
                        src: string;
                        mimeType?: string | undefined;
                        sizes?: string[] | undefined;
                        theme?: "dark" | "light" | undefined;
                    }[] | undefined;
                    name: string;
                    title?: string | undefined;
                } | undefined;
            } | undefined;
            content: ({
                type: "text";
                text: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                type: "image";
                data: string;
                mimeType: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                type: "audio";
                data: string;
                mimeType: string;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            } | {
                uri: string;
                description?: string | undefined;
                mimeType?: string | undefined;
                size?: number | undefined;
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
                icons?: {
                    src: string;
                    mimeType?: string | undefined;
                    sizes?: string[] | undefined;
                    theme?: "dark" | "light" | undefined;
                }[] | undefined;
                name: string;
                title?: string | undefined;
                type: "resource_link";
            } | {
                type: "resource";
                resource: {
                    uri: string;
                    mimeType?: string | undefined;
                    _meta?: {
                        [x: string]: unknown;
                    } | undefined;
                    text: string;
                } | {
                    uri: string;
                    mimeType?: string | undefined;
                    _meta?: {
                        [x: string]: unknown;
                    } | undefined;
                    blob: string;
                };
                annotations?: {
                    audience?: ("assistant" | "user")[] | undefined;
                    priority?: number | undefined;
                    lastModified?: string | undefined;
                } | undefined;
                _meta?: {
                    [x: string]: unknown;
                } | undefined;
            })[];
            structuredContent?: unknown;
            isError?: boolean | undefined;
        } & {
            structuredContent: {
                found: true;
                partial: boolean;
                score: number;
                person: {
                    name: string | null;
                    email: string | null;
                    bio: string | null;
                    location: string | null;
                    currentRole: {
                        title: string | null;
                        companyName: string | null;
                        companyDomain: string | null;
                        location: string | null;
                        startYear: number | null;
                        endYear: number | null;
                    } | null;
                    socialUrls: string[];
                    websiteUrls: string[];
                    experience: {
                        title: string | null;
                        companyName: string | null;
                        companyDomain: string | null;
                        location: string | null;
                        startYear: number | null;
                        endYear: number | null;
                    }[];
                    education: {
                        school: string | null;
                        degree: string | null;
                        fieldOfStudy: string | null;
                    }[];
                    skills: string[];
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
