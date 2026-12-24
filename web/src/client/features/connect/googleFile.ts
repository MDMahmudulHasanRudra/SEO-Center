/** The places Google sends people back to (GoogleProduct.CallbackPath and sign-in). */
export const REDIRECTS = [
  ["/api/gsc/oauth/callback", "Search Console"],
  ["/api/ga4/oauth/callback", "Analytics"],
  ["/api/auth/callback/google", "Google sign-in"],
] as const;

/**
 * Reads the client_secret JSON Google lets you download, here in the browser:
 * only the client ID and secret are sent on. Null when the text isn't JSON.
 */
export function readGoogleFile(text: string, origin: string) {
  if (!text.trim().startsWith("{")) return null;
  let file: {
    web?: {
      client_id?: unknown;
      client_secret?: unknown;
      redirect_uris?: unknown;
    };
    installed?: unknown;
  };
  try {
    file = JSON.parse(text);
  } catch {
    return { error: "That file is damaged. Download it from Google again." };
  }
  if (file.installed)
    return {
      error:
        "This client is for a desktop app. In Google Cloud create a client of type Web application and drop that file.",
    };
  const { client_id: id, client_secret: secret } = file.web ?? {};
  if (typeof id !== "string" || typeof secret !== "string")
    return {
      error:
        "This isn't a Google client file with an ID and secret. Download the JSON from the client you created.",
    };
  const listed = file.web?.redirect_uris;
  const known = Array.isArray(listed) ? listed : [];
  return {
    values: { "Google:ClientId": id, "Google:ClientSecret": secret },
    missing: REDIRECTS.map(([path]) => origin + path).filter(
      (address) => !known.includes(address),
    ),
  };
}
