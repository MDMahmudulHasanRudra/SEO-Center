import type { BillingCustomerContext } from "@/server/billing/subscription";
export declare const PEOPLE_SENIORITIES: readonly ["internship", "entry_level", "associate", "mid_senior_level", "director", "executive"];
export type PeopleSeniority = (typeof PEOPLE_SENIORITIES)[number];
export type SearchPeopleInput = {
    query?: string;
    mode: "fast" | "ultra";
    countries?: string[];
    yearsOfExperienceMin?: number;
    yearsOfExperienceMax?: number;
    titles?: string[];
    seniorities?: PeopleSeniority[];
    companyDomains?: string[];
    excludedCompanyDomains?: string[];
    skills?: string[];
    cursor?: string;
};
export declare function searchPeople(customer: BillingCustomerContext, input: SearchPeopleInput): Promise<{
    people: {
        name: string | null;
        title: string | null;
        seniority: string | null;
        companyName: string | null;
        companyDomain: string | null;
        location: string | null;
        yearsOfExperience: number | null;
        isFounder: boolean | null;
        profiles: string[];
        skills: string[];
        schools: string[];
        description: string | null;
        matchConfidence: number | null;
    }[];
    nextCursor: string | null;
}>;
export type EnrichPersonInput = {
    socialUrls?: string[];
    email?: string;
    firstName?: string;
    lastName?: string;
    companyName?: string;
    companyDomain?: string;
    city?: string;
    region?: string;
    country?: string;
};
export declare function enrichPerson(customer: BillingCustomerContext, input: EnrichPersonInput): Promise<{
    found: false;
    partial: boolean;
    score: null;
    person: null;
} | {
    found: true;
    partial: boolean;
    score: number;
    person: {
        name: string | null;
        email: string | null;
        bio: string | null;
        location: string | null;
        currentRole: {
            title: string | null;
            companyName: string | null;
            companyDomain: string | null;
            location: string | null;
            startYear: number | null;
            endYear: number | null;
        } | null;
        socialUrls: string[];
        websiteUrls: string[];
        experience: {
            title: string | null;
            companyName: string | null;
            companyDomain: string | null;
            location: string | null;
            startYear: number | null;
            endYear: number | null;
        }[];
        education: {
            school: string | null;
            degree: string | null;
            fieldOfStudy: string | null;
        }[];
        skills: string[];
    };
}>;
