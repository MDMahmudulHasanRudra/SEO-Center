export declare function isAuditRenderingAllowed(): Promise<boolean>;
/**
 * Why a rendered audit can't start here, for the person who asked (and the
 * agent, as the tool's answer). Behind an Every App gateway the key is the
 * gateway's to set; elsewhere the deployment needs a renderer of its own.
 */
export declare function auditRenderingUnavailableMessage(): Promise<string>;
