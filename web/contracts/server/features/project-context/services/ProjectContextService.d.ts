import { type ContextAuthor, type KeyPageRole, type ProjectContextSectionKey, type ProjectContextUpdate } from "@/types/schemas/projectContext";
type ProjectContext = {
    /** The name AI visibility looks for. Null uses the project name. */
    brandName: string | null;
    sections: {
        key: ProjectContextSectionKey;
        content: string;
        updatedAt: string;
        updatedBy: ContextAuthor;
    }[];
    /** Typed sections with nothing stored, so agents know what to fill. */
    missingSections: ProjectContextSectionKey[];
    customSections: {
        slug: string;
        title: string | null;
        content: string;
        updatedAt: string;
        updatedBy: ContextAuthor;
    }[];
    competitors: {
        id: string;
        domain: string;
        name: string | null;
        notes: string | null;
        updatedAt: string;
        updatedBy: ContextAuthor;
    }[];
    keyPages: {
        id: string;
        url: string;
        role: KeyPageRole;
        topic: string | null;
        notes: string | null;
        updatedAt: string;
        updatedBy: ContextAuthor;
    }[];
    researchLog: {
        id: string;
        entryDate: string;
        summary: string;
        createdBy: ContextAuthor;
    }[];
    /**
     * The project's report templates. They belong to the reports feature, but
     * this digest is the one block every skill already reads, so it is where
     * agents discover them.
     */
    reportTemplates: {
        name: string;
        description: string;
    }[];
};
export declare function getProjectContext(projectId: string): Promise<ProjectContext>;
/**
 * Applies the patch ops in order, then returns the resulting context. The batch
 * is resolved and capped up front, so a call that trips a limit writes nothing
 * at all rather than leaving the project half-updated.
 */
export declare function applyContextUpdates(projectId: string, updates: ProjectContextUpdate[], updatedBy: ContextAuthor): Promise<ProjectContext>;
/**
 * The markdown digest returned by the project context tools. Typed sections are
 * always listed — an empty one shows up as missing, which is the signal agents
 * use to offer setup.
 *
 * The report-templates section is omitted entirely when there are none, so a
 * project with no templates reads exactly as it did before.
 */
export declare function renderProjectContextMarkdown(context: ProjectContext): string;
export declare const ProjectContextService: {
    readonly saveGoal: (projectId: string, content: string) => Promise<void>;
    readonly getProjectContext: typeof getProjectContext;
    readonly applyContextUpdates: typeof applyContextUpdates;
    readonly renderProjectContextMarkdown: typeof renderProjectContextMarkdown;
};
export {};
