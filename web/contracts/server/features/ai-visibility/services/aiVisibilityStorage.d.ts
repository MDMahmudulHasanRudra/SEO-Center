/** Generated exports are private project data. */
export declare function deleteProjectAiObjects(bucket: R2Bucket, projectId: string): Promise<number>;
/** Exports carry their expiry; anything without one is stale. */
export declare function aiObjectHasExpired(object: Pick<R2Object, "customMetadata">, now: number): boolean;
