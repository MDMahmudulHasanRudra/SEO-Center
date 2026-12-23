import { userSignupCampaigns } from "@/db/schema";
import type { Currency } from "@/shared/currency";
import type { DistanceUnit } from "@/shared/distance-unit";
type DelegatedOrganizationInput = {
    id: string;
    name: string;
    slug: string;
};
declare function upsertDelegatedOrganization(input: DelegatedOrganizationInput): Promise<void>;
declare function findFirstOrganizationIdForUser(userId: string): Promise<string>;
declare function findFirstFoundedOrganizationIdForUser(userId: string): Promise<string>;
declare function getHostedUser(userId: string): Promise<{
    email: string;
    id: string;
    name: string;
} | undefined>;
declare function getOrganizationOwner(organizationId: string): Promise<{
    id: string;
    email: string;
}>;
/** Names for a set of user ids in one query; missing ids are simply absent. */
declare function getHostedUserNames(userIds: string[]): Promise<{
    id: string;
    name: string;
}[]>;
declare function getMembership(userId: string, organizationId: string): Promise<{
    role: string;
}>;
declare function getMemberInOrganization(memberId: string, organizationId: string): Promise<{
    userId: string;
    role: string;
} | null>;
declare function transferOwnership(input: {
    organizationId: string;
    ownerUserId: string;
    newOwnerMemberId: string;
}): Promise<void>;
declare function findNewestMembershipForUser(userId: string): Promise<{
    organizationId: string;
    role: string;
}>;
declare function listMembershipsForUser(userId: string): Promise<{
    organizationId: string;
    organizationName: string;
    role: string;
}[]>;
declare function hasPendingInvitationForEmail(email: string): Promise<boolean>;
declare function hasAnyUser(): Promise<boolean>;
declare function getLastActiveOrganizationId(userId: string): Promise<string | null>;
declare function setLastActiveOrganization(userId: string, organizationId: string): Promise<void>;
declare function isAnalyticsOptedOut(userId: string): Promise<boolean>;
type Signup = typeof userSignupCampaigns.$inferSelect;
declare function saveSignupCampaign(userId: string, campaign: {
    organizationId: string;
} | (Omit<Signup, "userId" | "organizationId"> & {
    entry: "mcp" | "app";
})): Promise<void>;
declare function setTermsAcceptance(userId: string, version: string, acceptedAt: Date): Promise<void>;
declare function setProductUpdatesOptIn(userId: string, optIn: boolean, changedAt: Date): Promise<void>;
/** Syncs a Loops unsubscribe, hard bounce or spam report back to the user row.
 *  Matches by Loops' userId when present, falling back to email for contacts
 *  created before userId sync. */
declare function optOutProductUpdatesByContact(input: {
    userId?: string;
    email?: string;
    changedAt: Date;
}): Promise<number>;
declare function getDistanceUnit(userId: string): Promise<DistanceUnit | null>;
declare function setDistanceUnit(userId: string, unit: DistanceUnit): Promise<void>;
declare function getCurrency(userId: string): Promise<Currency | null>;
declare function setCurrency(userId: string, currency: Currency): Promise<void>;
export declare const AuthRepository: {
    readonly upsertDelegatedOrganization: typeof upsertDelegatedOrganization;
    readonly findFirstOrganizationIdForUser: typeof findFirstOrganizationIdForUser;
    readonly findFirstFoundedOrganizationIdForUser: typeof findFirstFoundedOrganizationIdForUser;
    readonly findNewestMembershipForUser: typeof findNewestMembershipForUser;
    readonly getMembership: typeof getMembership;
    readonly getMemberInOrganization: typeof getMemberInOrganization;
    readonly transferOwnership: typeof transferOwnership;
    readonly listMembershipsForUser: typeof listMembershipsForUser;
    readonly getLastActiveOrganizationId: typeof getLastActiveOrganizationId;
    readonly setLastActiveOrganization: typeof setLastActiveOrganization;
    readonly setTermsAcceptance: typeof setTermsAcceptance;
    readonly setProductUpdatesOptIn: typeof setProductUpdatesOptIn;
    readonly optOutProductUpdatesByContact: typeof optOutProductUpdatesByContact;
    readonly getDistanceUnit: typeof getDistanceUnit;
    readonly setDistanceUnit: typeof setDistanceUnit;
    readonly getCurrency: typeof getCurrency;
    readonly setCurrency: typeof setCurrency;
    readonly getHostedUser: typeof getHostedUser;
    readonly getHostedUserNames: typeof getHostedUserNames;
    readonly getOrganizationOwner: typeof getOrganizationOwner;
    readonly hasPendingInvitationForEmail: typeof hasPendingInvitationForEmail;
    readonly hasAnyUser: typeof hasAnyUser;
    readonly isAnalyticsOptedOut: typeof isAnalyticsOptedOut;
    readonly saveSignupCampaign: typeof saveSignupCampaign;
};
export {};
