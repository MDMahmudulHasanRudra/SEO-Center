import { fn } from "@/api/fn";

export type FoundPlace = {
  name: string;
  address: string;
  latitude: number;
  longitude: number;
  phone: string | null;
  website: string | null;
  hours: string | null;
  mapUrl: string;
};
export type NearbyBusiness = {
  name: string;
  address: string | null;
  phone: string | null;
  website: string | null;
  hours: string | null;
  meters: number;
  mapUrl: string;
};

export const getMapSource = fn<
  { projectId: string },
  { google: boolean; tileUrl: string }
>("google-maps/getMapSource");

export const findPlaces = fn<
  { projectId: string; query: string },
  { ok: boolean; message: string | null; places: FoundPlace[] }
>("nearby/findPlaces");

export const listNearby = fn<
  {
    projectId: string;
    latitude: number;
    longitude: number;
    type: string;
    meters: number;
  },
  { ok: boolean; message: string | null; businesses: NearbyBusiness[] }
>("nearby/listNearby");
