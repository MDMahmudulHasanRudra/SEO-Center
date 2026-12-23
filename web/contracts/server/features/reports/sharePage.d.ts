/**
 * The public page. Reads the same row the raw endpoint reads and puts the frame
 * pointing at `/s/<token>/raw` straight into the HTML, so the browser requests
 * the document as soon as it has parsed the head. `nonce` is the one the
 * response's Content-Security-Policy names (server.ts), for the Share script.
 */
export declare function renderSharePage(token: string, request: Request, nonce: string): Promise<Response>;
