import { useEffect, useRef, useState } from "react";
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { DomEvent, type Map } from "leaflet";
import { MapPinIcon, ArrowClockwiseIcon } from "@phosphor-icons/react";
import { TileLayer, useMap, useMapEvents } from "react-leaflet";
import { getMapSource } from "@/api/localSeo";
import { getLocalMapCopyright } from "@/serverFunctions/google-maps";
import type { GoogleMapsViewport } from "@/types/schemas/google-maps";
import googleMapsLogo from "./google-maps-logo.svg";

function readViewport(map: Map): GoogleMapsViewport {
  const bounds = map.getBounds();
  const southWest = map.wrapLatLng(bounds.getSouthWest());
  const northEast = map.wrapLatLng(bounds.getNorthEast());
  return {
    // Tiles are drawn at the nearest whole zoom, which is what the copyright covers.
    zoom: Math.round(map.getZoom()),
    north: Math.min(85.0511287798, northEast.lat),
    south: Math.max(-85.0511287798, southWest.lat),
    east: northEast.lng,
    west: southWest.lng,
  };
}

const OSM_TILES = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";

/** OpenStreetMap's tiles with the credit its tile policy requires. */
function OpenTiles({ url }: { url: string }) {
  const credit = useRef<HTMLDivElement>(null);
  // Following a credit link must not move the grid's center.
  useEffect(() => {
    if (credit.current) DomEvent.disableClickPropagation(credit.current);
  }, []);
  return (
    <>
      <TileLayer
        url={url}
        maxNativeZoom={19}
        maxZoom={22}
        referrerPolicy="strict-origin-when-cross-origin"
      />
      <div className="leaflet-bottom leaflet-right o-ls-gmaps-attribution">
        <div ref={credit} className="leaflet-control o-ls-gmaps-copyright">
          ©{" "}
          <a
            href="https://www.openstreetmap.org/copyright"
            target="_blank"
            rel="noreferrer"
          >
            OpenStreetMap contributors
          </a>
          {" · "}
          <a
            href="https://www.openstreetmap.org/fixthemap"
            target="_blank"
            rel="noreferrer"
          >
            Report a map issue
          </a>
        </div>
      </div>
    </>
  );
}

/**
 * The map's background: Google's when a Google Maps key is saved, otherwise
 * OpenStreetMap's, so there is always a map under the pins.
 */
export function GoogleMapsTiles({ projectId }: { projectId: string }) {
  const source = useQuery({
    queryKey: ["localSeo", projectId, "map-source"],
    queryFn: () => getMapSource({ projectId }),
    retry: false,
  });
  if (source.isPending) return null;
  const osm = source.data?.tileUrl ?? OSM_TILES;
  return source.data?.google ? (
    <GoogleTiles projectId={projectId} osm={osm} />
  ) : (
    <OpenTiles url={osm} />
  );
}

/** Google's tiles, logo and copyright line. */
function GoogleTiles({ projectId, osm }: { projectId: string; osm: string }) {
  const map = useMap();
  const note = useRef<HTMLDivElement>(null);
  const [viewport, setViewport] = useState(() => readViewport(map));
  // The map only moves when its container resizes and the grid is refitted.
  useMapEvents({ moveend: () => setViewport(readViewport(map)) });
  const copyright = useQuery({
    queryKey: ["localSeo", projectId, "map-copyright", viewport],
    queryFn: () => getLocalMapCopyright({ data: { projectId, viewport } }),
    // Copyright is used only for the current viewport; do not retain old views,
    // but keep showing the last one so the tiles stay mounted while it loads.
    gcTime: 0,
    placeholderData: keepPreviousData,
    retry: false,
  });

  // A click on the note's button must not reach the map, where it would
  // move the grid's center.
  useEffect(() => {
    if (note.current) DomEvent.disableClickPropagation(note.current);
  }, [copyright.isError]);

  if (copyright.isError) {
    // The map still shows, from OpenStreetMap, with a note saying why.
    return (
      <>
        <OpenTiles url={osm} />
        <div
          ref={note}
          className="o-ls-map-note"
          role="status"
          title="Google Maps tiles couldn't load. Check the map key's access and quota. Showing OpenStreetMap instead."
        >
          <MapPinIcon aria-hidden />
          <span>
            <b>Google Maps unavailable</b> Showing OpenStreetMap.
          </span>
          <button
            type="button"
            className="o-ls-x"
            aria-label="Try loading Google Maps again"
            title="Try again"
            disabled={copyright.isFetching}
            onClick={() => void copyright.refetch()}
          >
            <ArrowClockwiseIcon aria-hidden />
          </button>
        </div>
      </>
    );
  }
  if (copyright.isPending) return null;

  return (
    <>
      <TileLayer
        url={`/api/local-seo/maps/${encodeURIComponent(projectId)}/{z}/{x}/{y}`}
        maxZoom={22}
      />
      <div className="leaflet-bottom leaflet-left">
        <div className="leaflet-control o-ls-gmaps-logo">
          <img src={googleMapsLogo} alt="Google Maps" />
        </div>
      </div>
      <div className="leaflet-bottom leaflet-right o-ls-gmaps-attribution">
        <div className="leaflet-control o-ls-gmaps-copyright">
          {copyright.data}
        </div>
      </div>
    </>
  );
}
