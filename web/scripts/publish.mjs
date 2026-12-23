// Puts the built app where the .NET server serves it from.
import { cp, rm } from "node:fs/promises";
import { fileURLToPath } from "node:url";

const target = fileURLToPath(new URL("../../api/src/Seo.Api/wwwroot", import.meta.url));
await rm(target, { recursive: true, force: true });
await cp(fileURLToPath(new URL("../dist", import.meta.url)), target, { recursive: true });
console.log("published to api/src/Seo.Api/wwwroot");
