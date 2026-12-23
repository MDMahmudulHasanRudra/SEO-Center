export type ShopifySignatureProblem = {
    reason: "wrong_domain";
    host: string;
    signedHost: string;
} | {
    reason: "invalid";
    host: string;
};
/**
 * Null means the signature is fine for `host`, or couldn't be checked: an
 * unreachable key directory or a runtime without Ed25519 verify must not
 * block a save.
 */
export declare function checkShopifySignature(input: {
    host: string;
    signatureInput: string;
    signature: string;
}): Promise<ShopifySignatureProblem | null>;
