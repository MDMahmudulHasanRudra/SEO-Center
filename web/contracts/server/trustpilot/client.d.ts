export type TrustpilotConfig = {
    apiKey: string;
    apiSecret: string;
    businessUnitId: string;
    /** Required with client-credentials tokens: the business user the
     *  invitations are sent on behalf of. */
    businessUserId: string;
    /** Unset uses the account's default invitation template. */
    templateId?: string;
};
export declare function getTrustpilotAccessToken(config: TrustpilotConfig): Promise<string>;
/**
 * Asks Trustpilot to email a service review invitation at `preferredSendTime`
 * (Trustpilot holds it until then). Sender, reply-to, template default and
 * reminder come from the business app's Invitation settings.
 */
export declare function createTrustpilotInvitation(config: TrustpilotConfig, accessToken: string, invitation: {
    email: string;
    name: string;
    referenceNumber: string;
    tags: string[];
    preferredSendTime: Date;
}): Promise<void>;
/** Deletes everything Trustpilot holds from invitations sent to these
 *  addresses. Irreversible; reviews already written stay up. */
export declare function deleteTrustpilotInvitationData(config: TrustpilotConfig, accessToken: string, emails: string[]): Promise<void>;
