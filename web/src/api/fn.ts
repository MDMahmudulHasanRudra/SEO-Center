import { rpc } from "@/client/lib/rpc";

/** A server function of ours, typed by hand: `[Rpc("module/name")]` on the server. */
export function fn<Input, Output>(path: `${string}/${string}`) {
  const call = rpc(path);
  return (input: Input, signal?: AbortSignal): Promise<Output> =>
    call({ data: input, signal });
}
