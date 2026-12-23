import type { DistanceUnit } from "@/shared/distance-unit";
/** The user's saved unit, or `fallback` when they haven't picked one. */
declare function get(input: {
    userId: string;
    fallback: DistanceUnit;
}): Promise<DistanceUnit>;
declare function set(input: {
    userId: string;
    unit: DistanceUnit;
}): Promise<void>;
export declare const DistanceUnitService: {
    get: typeof get;
    set: typeof set;
};
export {};
