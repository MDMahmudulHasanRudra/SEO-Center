import type { ArchivedProjectInput } from "@/types/schemas/projects";
/**
 * Permanently deletes an archived project. The database rows go first, in one
 * cascading delete, so the project disappears even if a cleanup below fails.
 * The files and chat transcripts kept outside the database are then removed
 * best-effort. Audit scratchpads aren't listed: they self-destroy within 7
 * days and hold no more than the deleted audit rows did.
 */
export declare function deleteArchivedProject(organizationId: string, input: ArchivedProjectInput): Promise<{
    success: boolean;
}>;
