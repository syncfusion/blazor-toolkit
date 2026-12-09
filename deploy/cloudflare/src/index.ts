import { Container, getContainer } from "@cloudflare/containers";

/** Public path the sample browser is served under. Must match PathBase in the Dockerfile. */
const BASE = "/blazor-toolkit";
const SHARD_COOKIE = "bt_shard";

export interface Env {
  SAMPLES: DurableObjectNamespace<SamplesContainer>;
  SHARDS: string;
}

export class SamplesContainer extends Container<Env> {
  defaultPort = 8080;
  // Shorter means cheaper but more cold starts.
  sleepAfter = "15m";
  envVars: Record<string, string> = { PathBase: BASE };
}

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    const url = new URL(request.url);

    if (url.pathname === "/" || url.pathname === BASE) {
      return Response.redirect(new URL(`${BASE}/`, url).toString(), 302);
    }

    if (url.pathname.startsWith(`${BASE}/`)) {
      return routeToContainer(request, env);
    }

    return new Response("Not found", { status: 404 });
  },
};

/**
 * Interactive Server render mode keeps a SignalR circuit on one instance,
 * so each browser is pinned to one container instance with a cookie.
 */
async function routeToContainer(request: Request, env: Env): Promise<Response> {
  const shards = Math.max(1, Number.parseInt(env.SHARDS, 10) || 1);
  const pinned = readShardCookie(request.headers.get("Cookie"));
  const shard = pinned !== undefined ? pinned % shards : Math.floor(Math.random() * shards);

  const response = await getContainer(env.SAMPLES, `samples-${shard}`).fetch(request);

  // Keep an existing pin, and never touch a WebSocket upgrade.
  if (pinned !== undefined || response.status === 101) {
    return response;
  }

  const withPin = new Response(response.body, response);
  withPin.headers.append(
    "Set-Cookie",
    `${SHARD_COOKIE}=${shard}; Path=${BASE}; Secure; HttpOnly; SameSite=Lax`,
  );
  return withPin;
}

/** Returns the shard number from the Cookie header, or undefined when there's no valid pin. */
function readShardCookie(header: string | null): number | undefined {
  for (const part of (header ?? "").split(";")) {
    const eq = part.indexOf("=");
    if (eq < 0 || part.slice(0, eq).trim() !== SHARD_COOKIE) {
      continue;
    }
    const value = part.slice(eq + 1).trim();
    const shard = Number(value);
    return value !== "" && Number.isInteger(shard) && shard >= 0 ? shard : undefined;
  }
  return undefined;
}
