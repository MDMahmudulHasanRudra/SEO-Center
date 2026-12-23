export type Field = { key: string; label: string; hint?: string; type?: "date" | "datetime-local" | "lines" };
type Values = Record<string, string>;
type Kind = { label: string; fields: Field[]; build: (v: Values) => object; note?: string };

const lines = (text = "") =>
  text
    .split("\n")
    .map((line) => line.trim())
    .filter(Boolean)
    .map((line) => line.split("|").map((part) => part.trim()));

/** Empty boxes must not end up in the code, nor objects that only say their type. */
function clean(value: unknown): unknown {
  if (Array.isArray(value)) {
    const list = value.map(clean).filter((item) => item !== undefined);
    return list.length ? list : undefined;
  }
  if (value && typeof value === "object") {
    const entries = Object.entries(value)
      .map(([key, item]) => [key, clean(item)] as const)
      .filter(([, item]) => item !== undefined);
    return entries.some(([key]) => key !== "@type") ? Object.fromEntries(entries) : undefined;
  }
  return typeof value === "string" ? value.trim() || undefined : value;
}

const address = (v: Values) => ({
  "@type": "PostalAddress",
  streetAddress: v.street,
  addressLocality: v.city,
  postalCode: v.postcode,
  addressCountry: v.country,
});
const addressFields: Field[] = [
  { key: "street", label: "Street address" },
  { key: "city", label: "City" },
  { key: "postcode", label: "Post code" },
  { key: "country", label: "Country code", hint: "BD, GB, US" },
];

export const kinds: Record<string, Kind> = {
  localBusiness: {
    label: "Local business",
    fields: [
      { key: "name", label: "Business name" },
      ...addressFields,
      { key: "phone", label: "Phone" },
      { key: "url", label: "Website" },
      { key: "image", label: "Photo address" },
      { key: "price", label: "Price range", hint: "$$" },
      { key: "hours", label: "Opening hours, one line each", hint: "Mo-Fr 09:00-18:00", type: "lines" },
    ],
    build: (v) => ({
      "@type": "LocalBusiness",
      name: v.name,
      address: address(v),
      telephone: v.phone,
      url: v.url,
      image: v.image,
      priceRange: v.price,
      openingHours: lines(v.hours).map(([line]) => line),
    }),
  },
  product: {
    label: "Product",
    note: "Google needs a price, a review or a rating for a product.",
    fields: [
      { key: "name", label: "Product name" },
      { key: "image", label: "Photo address" },
      { key: "description", label: "Description" },
      { key: "brand", label: "Brand" },
      { key: "sku", label: "Product code (SKU)" },
      { key: "price", label: "Price", hint: "49.99" },
      { key: "currency", label: "Currency code", hint: "BDT, USD" },
      { key: "stock", label: "In stock? yes or no" },
    ],
    build: (v) => ({
      "@type": "Product",
      name: v.name,
      image: v.image,
      description: v.description,
      sku: v.sku,
      brand: { "@type": "Brand", name: v.brand },
      offers: v.price?.trim()
        ? {
            "@type": "Offer",
            price: v.price,
            priceCurrency: v.currency,
            availability: /^n/i.test(v.stock ?? "")
              ? "https://schema.org/OutOfStock"
              : /^y/i.test(v.stock ?? "")
                ? "https://schema.org/InStock"
                : "",
          }
        : undefined,
    }),
  },
  article: {
    label: "Article",
    fields: [
      { key: "headline", label: "Headline" },
      { key: "image", label: "Picture address" },
      { key: "author", label: "Author's name" },
      { key: "authorUrl", label: "Author's page" },
      { key: "published", label: "Published on", type: "date" },
      { key: "changed", label: "Last changed on", type: "date" },
    ],
    build: (v) => ({
      "@type": "Article",
      headline: v.headline,
      image: v.image,
      author: { "@type": "Person", name: v.author, url: v.authorUrl },
      datePublished: v.published,
      dateModified: v.changed,
    }),
  },
  breadcrumb: {
    label: "Breadcrumb",
    fields: [{ key: "steps", label: "One step per line: Name | address", hint: "Shop | https://example.com/shop", type: "lines" }],
    build: (v) => ({
      "@type": "BreadcrumbList",
      itemListElement: lines(v.steps).map(([name, item], i) => ({ "@type": "ListItem", position: i + 1, name, item })),
    }),
  },
  organization: {
    label: "Organization",
    fields: [
      { key: "name", label: "Name" },
      { key: "url", label: "Website" },
      { key: "logo", label: "Logo address" },
      { key: "email", label: "Public email" },
      { key: "phone", label: "Public phone" },
      { key: "profiles", label: "Your profiles elsewhere, one address per line", type: "lines" },
    ],
    build: (v) => ({
      "@type": "Organization",
      name: v.name,
      url: v.url,
      logo: v.logo,
      email: v.email,
      telephone: v.phone,
      sameAs: lines(v.profiles).map(([line]) => line),
    }),
  },
  event: {
    label: "Event",
    fields: [
      { key: "name", label: "Event name" },
      { key: "start", label: "Starts", type: "datetime-local" },
      { key: "end", label: "Ends", type: "datetime-local" },
      { key: "place", label: "Place name" },
      ...addressFields,
      { key: "description", label: "Description" },
      { key: "image", label: "Picture address" },
    ],
    build: (v) => ({
      "@type": "Event",
      name: v.name,
      startDate: v.start,
      endDate: v.end,
      location: { "@type": "Place", name: v.place, address: address(v) },
      description: v.description,
      image: v.image,
    }),
  },
  faq: {
    label: "FAQ",
    note: "Google no longer shows FAQ results. This code will not change how you look in Google.",
    fields: [{ key: "questions", label: "One per line: Question | answer", type: "lines" }],
    build: (v) => ({
      "@type": "FAQPage",
      mainEntity: lines(v.questions)
        .filter(([question, answer]) => question && answer)
        .map(([question, ...answer]) => ({
          "@type": "Question",
          name: question,
          acceptedAnswer: { "@type": "Answer", text: answer.join(" | ") },
        })),
    }),
  },
};

/** The script tag to paste. "<" is escaped so nothing typed can close the tag early. */
export function makeSchema(kind: string, values: Values): string {
  const body = clean(kinds[kind].build(values)) as object | undefined;
  if (!body || Object.keys(body).length < 2) return "";
  const json = JSON.stringify({ "@context": "https://schema.org", ...body }, null, 2).replace(/</g, "\\u003c");
  return `<script type="application/ld+json">\n${json}\n</script>`;
}
