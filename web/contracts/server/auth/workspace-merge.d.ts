declare function countLegacyWorkspaces(): Promise<number>;
declare function mergeLegacyWorkspaces(): Promise<{
    mergedWorkspaces: number;
}>;
export declare const WorkspaceMergeService: {
    readonly countLegacyWorkspaces: typeof countLegacyWorkspaces;
    readonly mergeLegacyWorkspaces: typeof mergeLegacyWorkspaces;
};
export {};
