declare function setOptIn(input: {
    userId: string;
    email: string;
    optIn: boolean;
}): Promise<void>;
export declare const ProductUpdatesService: {
    setOptIn: typeof setOptIn;
};
export {};
