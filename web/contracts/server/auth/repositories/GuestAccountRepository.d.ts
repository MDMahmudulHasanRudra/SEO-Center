declare function isRetiredUser(userId: string): Promise<boolean>;
/** Include retired guest grants in account erasure. */
declare function listClaimedGuestUserIds(userId: string): Promise<string[]>;
export declare const GuestAccountRepository: {
    readonly isRetiredUser: typeof isRetiredUser;
    readonly listClaimedGuestUserIds: typeof listClaimedGuestUserIds;
};
export {};
