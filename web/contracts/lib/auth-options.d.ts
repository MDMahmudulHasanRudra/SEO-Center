export declare const HOSTED_PASSWORD_MIN_LENGTH = 8;
export declare const HOSTED_PASSWORD_MAX_LENGTH = 128;
export declare const userAdditionalFields: {
    analyticsOptedOut: {
        type: "boolean";
        defaultValue: () => boolean;
        required: false;
        input: true;
    };
    termsAcceptedVersion: {
        type: "string";
        required: false;
        input: false;
    };
    termsAcceptedAt: {
        type: "date";
        required: false;
        input: false;
    };
    productUpdatesOptIn: {
        type: "boolean";
        required: false;
        input: false;
    };
    productUpdatesChangedAt: {
        type: "date";
        required: false;
        input: false;
    };
};
export declare const baseAuthOptions: {
    emailAndPassword: {
        enabled: boolean;
        disableSignUp: boolean;
        minPasswordLength: number;
        maxPasswordLength: number;
    };
    user: {
        additionalFields: {
            analyticsOptedOut: {
                type: "boolean";
                defaultValue: () => boolean;
                required: false;
                input: true;
            };
            termsAcceptedVersion: {
                type: "string";
                required: false;
                input: false;
            };
            termsAcceptedAt: {
                type: "date";
                required: false;
                input: false;
            };
            productUpdatesOptIn: {
                type: "boolean";
                required: false;
                input: false;
            };
            productUpdatesChangedAt: {
                type: "date";
                required: false;
                input: false;
            };
        };
    };
    session: {
        cookieCache: {
            enabled: boolean;
            maxAge: number;
            version: string;
        };
    };
};
