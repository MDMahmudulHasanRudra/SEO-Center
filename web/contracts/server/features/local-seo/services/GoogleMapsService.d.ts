import type { GoogleMapsViewport } from "@/types/schemas/google-maps";
declare function getCopyright(viewport: GoogleMapsViewport): Promise<string>;
declare function getTile(zoom: number, x: number, y: number): Promise<Response>;
export declare const GoogleMapsService: {
    getCopyright: typeof getCopyright;
    getTile: typeof getTile;
};
export {};
