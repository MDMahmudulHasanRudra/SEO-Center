// The bridge between the UI and the .NET API. Every function in
// src/serverFunctions is one of these. Types come from contracts/ (tsconfig
// paths), so this side stays untyped on purpose.
const CODE = /^[A-Z][A-Z_]+$/;

type Call = { data?: unknown; signal?: AbortSignal; headers?: HeadersInit };

export function rpc(path: string) {
  return async (options?: Call): Promise<any> => {
    const response = await fetch(`/api/rpc/${path}`, {
      method: "POST",
      credentials: "same-origin",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(options?.data ?? {}),
      signal: options?.signal,
    });
    if (response.status === 204) return undefined;
    // The chat reads its reply line by line.
    if (response.headers.get("content-type")?.includes("ndjson")) return response;
    const body = await response.json().catch(() => null);
    if (!response.ok) {
      // Components map the bare code to their own copy.
      const code = typeof body?.code === "string" ? body.code : "";
      throw new Error(CODE.test(code) ? code : "INTERNAL_ERROR");
    }
    // Some screens read one field as a promise, to paint the rest first.
    for (const key of DEFERRED[path] ?? [])
      if (body && key in body) body[key] = Promise.resolve(body[key]);
    return body;
  };
}

const DEFERRED: Record<string, string[]> = {
  "ai-search/explorePrompt": ["answers"],
  "keywords/researchKeywords": ["result"],
};
