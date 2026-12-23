export declare function verifySvixSignature(args: {
    headers: Headers;
    payload: string;
    secret: string;
    nowSeconds?: number;
}): Promise<boolean>;
