import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import {
  findPlaces,
  listNearby,
  type FoundPlace,
  type NearbyBusiness,
} from "@/api/localSeo";
import { PageFrame, Panel, PanelHead, Spinner } from "@/client/components/optic";
import { ConnectCard } from "@/client/features/connect/ConnectCard";
import { getStandardErrorMessage } from "@/client/lib/error-messages";
import { Tool } from "@/client/navigation/items";
import { ToolPageHead } from "@/client/navigation/ToolPageHead";

// The keys match NearbyBusinesses.Types on the server.
const TYPES = [
  ["restaurant", "Restaurants"],
  ["cafe", "Cafes"],
  ["fast_food", "Fast food"],
  ["bar", "Bars and pubs"],
  ["bakery", "Bakeries"],
  ["dentist", "Dentists"],
  ["doctor", "Doctors and clinics"],
  ["pharmacy", "Pharmacies"],
  ["vet", "Vets"],
  ["hairdresser", "Hairdressers"],
  ["beauty", "Beauty salons"],
  ["gym", "Gyms"],
  ["hotel", "Hotels and guest houses"],
  ["supermarket", "Supermarkets and small grocers"],
  ["clothes", "Clothes shops"],
  ["florist", "Florists"],
  ["car_repair", "Car repair"],
  ["estate_agent", "Estate agents"],
  ["lawyer", "Lawyers"],
  ["accountant", "Accountants"],
  ["plumber", "Plumbers"],
  ["electrician", "Electricians"],
] as const;

/** The Local page without DataForSEO: who is around a place, from OpenStreetMap. */
export function NearbyBusinesses({ projectId }: { projectId: string }) {
  const [text, setText] = useState("");
  const [center, setCenter] = useState<FoundPlace | null>(null);
  const [type, setType] = useState<string>(TYPES[0][0]);
  const [meters, setMeters] = useState(1000);
  const places = useMutation({
    mutationFn: (query: string) => findPlaces({ projectId, query }),
    onSuccess: (data) => setCenter(data.places[0] ?? null),
  });
  const nearby = useMutation({
    mutationFn: (at: FoundPlace) =>
      listNearby({
        projectId,
        latitude: at.latitude,
        longitude: at.longitude,
        type,
        meters,
      }),
  });
  const failure = (error: unknown) =>
    getStandardErrorMessage(error, "That didn't work. Try again.");

  return (
    <PageFrame
      head={
        <ToolPageHead
          tool={Tool.RankTracking}
          description="See which businesses of your kind are around you."
        />
      }
    >
      <Panel labelledBy="nearby-title">
        <PanelHead id="nearby-title" title="Businesses around you" />
        <div className="flex flex-col gap-3 px-5 pt-1 pb-5">
          <p>
            A free list from OpenStreetMap, a map that volunteers keep up to
            date. It is <strong>not a ranking</strong>: it does not show who
            comes first on Google, and some businesses may be missing.
          </p>
          <form
            className="flex flex-wrap items-end gap-2"
            onSubmit={(event) => {
              event.preventDefault();
              if (!text.trim()) return;
              nearby.reset();
              places.mutate(text.trim());
            }}
          >
            <label className="flex min-w-0 flex-1 basis-60 flex-col gap-1">
              Your business name, street or town
              <span className="o-field">
                <input
                  value={text}
                  maxLength={150}
                  placeholder="High Street, Oxford"
                  onChange={(event) => setText(event.target.value)}
                />
              </span>
            </label>
            <button
              type="submit"
              className="o-btn o-btn-primary"
              disabled={places.isPending || !text.trim()}
            >
              {places.isPending ? <Spinner size="xs" /> : null}
              Find place
            </button>
          </form>
          <div role="status">
            {places.isError ? failure(places.error) : places.data?.message}
            {places.data?.ok && places.data.places.length === 0
              ? "No place found. Try a street and town."
              : null}
          </div>

          {center && places.data ? (
            <>
              <fieldset className="flex flex-col gap-2">
                <legend>Which one is it?</legend>
                {places.data.places.map((place) => (
                  <label key={place.mapUrl} className="flex items-start gap-2">
                    <input
                      type="radio"
                      name="nearby-center"
                      checked={center === place}
                      onChange={() => {
                        setCenter(place);
                        nearby.reset();
                      }}
                    />
                    <span className="min-w-0 break-words">
                      {place.address}
                      <Details of={place} />
                    </span>
                  </label>
                ))}
              </fieldset>
              <div className="flex flex-wrap items-end gap-2">
                <label className="flex flex-col gap-1">
                  Kind of business
                  <span className="o-field">
                    <select
                      value={type}
                      onChange={(event) => {
                        setType(event.target.value);
                        nearby.reset();
                      }}
                    >
                      {TYPES.map(([value, label]) => (
                        <option key={value} value={value}>
                          {label}
                        </option>
                      ))}
                    </select>
                  </span>
                </label>
                <label className="flex flex-col gap-1">
                  Within
                  <span className="o-field">
                    <select
                      value={meters}
                      onChange={(event) => {
                        setMeters(Number(event.target.value));
                        nearby.reset();
                      }}
                    >
                      <option value={500}>500 m</option>
                      <option value={1000}>1 km</option>
                      <option value={2000}>2 km</option>
                      <option value={5000}>5 km</option>
                    </select>
                  </span>
                </label>
                <button
                  type="button"
                  className="o-btn o-btn-primary"
                  disabled={nearby.isPending}
                  onClick={() => nearby.mutate(center)}
                >
                  {nearby.isPending ? <Spinner size="xs" /> : null}
                  Show businesses
                </button>
              </div>
              <div role="status">
                {nearby.isError ? failure(nearby.error) : nearby.data?.message}
                {nearby.data?.ok && nearby.data.businesses.length === 0
                  ? "None of this kind are on OpenStreetMap here. Try a wider distance."
                  : null}
              </div>
              {nearby.data?.businesses.length ? (
                <Results businesses={nearby.data.businesses} />
              ) : null}
            </>
          ) : null}
          <p>
            Data ©{" "}
            <a
              className="underline"
              href="https://www.openstreetmap.org/copyright"
              target="_blank"
              rel="noreferrer"
            >
              OpenStreetMap contributors
            </a>
          </p>
        </div>
      </Panel>
      <ConnectCard
        id="dataforseo"
        title="See where you rank on Google Maps"
      >
        Connect DataForSEO to check your Google Maps position point by point
        across your area.
      </ConnectCard>
    </PageFrame>
  );
}

function Results({ businesses }: { businesses: NearbyBusiness[] }) {
  return (
    <ul className="flex flex-col gap-2" aria-label="Businesses, nearest first">
      {businesses.map((business) => (
        <li
          key={`${business.mapUrl}${business.name}`}
          className="min-w-0 break-words"
        >
          <a
            className="underline"
            href={business.mapUrl}
            target="_blank"
            rel="noreferrer"
          >
            {business.name}
          </a>
          {` · ${business.meters} m`}
          {business.address ? ` · ${business.address}` : null}
          <Details of={business} />
        </li>
      ))}
    </ul>
  );
}

/** What the map knows about a listing: worth checking against your own. */
function Details({
  of,
}: {
  of: { phone: string | null; website: string | null; hours: string | null };
}) {
  if (!of.phone && !of.website && !of.hours) return null;
  return (
    <span className="block break-words">
      {[of.phone, of.hours].filter(Boolean).join(" · ")}{" "}
      {of.website ? (
        <a
          className="underline"
          href={of.website}
          target="_blank"
          rel="noreferrer nofollow"
        >
          Website
        </a>
      ) : null}
    </span>
  );
}
