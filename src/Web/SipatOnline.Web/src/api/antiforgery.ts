import { asOffline, readError } from './apiError';

/** A token asked on a stuck mobile network gives up, so the writes waiting for it fail and retry instead of hanging. */
const ANTIFORGERY_TIMEOUT_MS = 15_000;

async function getAntiforgeryToken(): Promise<string> {
  const response = await fetch('/api/identity/antiforgery', {
    credentials: 'include',
    signal: typeof AbortSignal.timeout === 'function' ? AbortSignal.timeout(ANTIFORGERY_TIMEOUT_MS) : undefined,
    headers: { Accept: 'application/json' },
  }).catch((error: unknown) => { throw asOffline(error); });

  if (!response.ok) {
    throw await readError(response);
  }

  const payload = (await response.json()) as { requestToken?: string };
  if (!payload.requestToken) {
    throw new Error('A API não retornou o token antifalsificação.');
  }

  return payload.requestToken;
}

/** Reused across writes: one GET /antiforgery per session instead of one per save. */
let cachedAntiforgeryToken: string | null = null;
/** The one being asked: a write that comes while it is on its way waits for it instead of asking again. */
let pendingAntiforgeryToken: Promise<string> | null = null;

/** The next write fetches a fresh token (the signed-in person changed or the session ended). */
export function forgetAntiforgeryToken(): void {
  cachedAntiforgeryToken = null;
  pendingAntiforgeryToken = null;
}

export async function currentAntiforgeryToken(): Promise<string> {
  if (cachedAntiforgeryToken) return cachedAntiforgeryToken;
  const pending = pendingAntiforgeryToken ??= getAntiforgeryToken();
  try {
    const token = await pending;
    // forgotten while it came: it is handed to who asked, and not kept
    if (pendingAntiforgeryToken === pending) cachedAntiforgeryToken = token;
    return token;
  } finally {
    if (pendingAntiforgeryToken === pending) pendingAntiforgeryToken = null;
  }
}

/** A fresh one, when the server refused the one that was kept: it belongs to the signed-in person. */
export function renewedAntiforgeryToken(): Promise<string> {
  cachedAntiforgeryToken = null;
  return currentAntiforgeryToken();
}

const antiforgeryRejectionTitle = 'Token antifalsificação inválido.';

export async function isAntiforgeryRejection(response: Response): Promise<boolean> {
  if (response.status !== 400 || typeof response.clone !== 'function') return false;
  try {
    const problem = (await response.clone().json()) as { title?: string };
    return problem?.title === antiforgeryRejectionTitle;
  } catch {
    return false;
  }
}

export async function primeAntiforgeryToken(): Promise<void> {
  try {
    await currentAntiforgeryToken();
  } catch {
    // The measurement must never disturb the video.
  }
}
