export declare function getJsonFromR2(key: string): Promise<string>;
export declare function putTextToR2(key: string, body: string): Promise<{
    key: string;
    sizeBytes: number;
}>;
/** Deletes every object under `prefix`; returns how many were removed. */
export declare function deleteR2Prefix(bucket: R2Bucket, prefix: string): Promise<number>;
