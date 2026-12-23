import { reportFailedRequest } from '../telemetry';
import type { CompanyPlan } from './companies';

export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly code?: string,
    /** Refused by the company's plan: the first plan that has it, and what it is. */
    public readonly plan?: CompanyPlan,
    public readonly feature?: string,
    /** Refused because the company's SIPAT is over: its last open day (yyyy-MM-dd) and its name. */
    public readonly accessUntil?: string,
    public readonly company?: string,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

export let companyAdministrationId: string | null = null;

export function configureCompanyAdministration(companyId: string | null): void {
  companyAdministrationId = companyId;
}

/** The address is a partner's own: there, a company set is one of the partner's, with its manager in it. */
let partnerAddress = false;
export function setPartnerAddress(): void { partnerAddress = true; }

/**
 * The partner's manager is inside one of the partner's companies: the server lets through only what a manager may do
 * there (its list), so the screens show what is read and hide what would be refused, the chat's help included.
 */
export const partnerActing = (): boolean => partnerAddress && companyAdministrationId !== null;

/** The operation seeing a partner's pages as the partner does (only reads): the partner it sees as, or none. */
let seeingPartner: string | null = null;
export function seeAsPartner(partnerId: string | null): void { seeingPartner = partnerId; }

/**
 * Who only reads the chat: a partner's manager, in its companies or at its own address, and the operation seeing as a
 * partner. They read every group and write in none; what the server would refuse is not offered.
 */
export const readsChatOnly = (): boolean => partnerAddress || seeingPartner !== null;

/**
 * Where a page of many companies (likes, comments, chat...) reads: the partner's routes at its address (outside its
 * companies) or while the operation sees as a partner, the operation's anywhere else. The server decides the companies.
 */
export const manyCompanies = (path: string): string =>
  `${(partnerAddress && companyAdministrationId === null) || seeingPartner ? '/api/partner' : '/api/platform'}${path}`;

const companyPage = /^\/platform\/companies\/([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})(?:\/|$)/i;

/**
 * The company whose admin routes the operation is calling: the one a screen set, or else the one in the address of the
 * operation's pages of a company (/platform/companies/{id}/…). The screen sets it in an effect, and React can run that
 * effect's cleanup while the page is still there (a page loading on demand hides and shows what is on screen): the
 * address does not change under the page, so a call made in that moment still goes to its company.
 * Only for /api/admin: the branding read with a company would paint the operation's own portal as that company.
 */
export function adminCompany(): string | null {
  if (companyAdministrationId) return companyAdministrationId;
  return typeof window === 'undefined' ? null : companyPage.exec(window.location.pathname)?.[1] ?? null;
}

/**
 * The first calls of the portal are started by `public/boot.js` while the app is still downloading. Each answer is
 * taken once; a missing or failed one gives null, and the caller asks the usual way.
 */
export async function takeBoot<T>(name: 'branding' | 'session' | 'home', read: (response: Response) => Promise<T | undefined>): Promise<T | undefined> {
  const boot = (globalThis as { __sipatBoot?: Record<string, Promise<Response> | undefined> }).__sipatBoot;
  const pending = boot?.[name];
  if (!boot || !pending) return undefined;
  boot[name] = undefined;
  try { return await read(await pending); } catch { return undefined; }
}
export const okJson = async <T,>(response: Response): Promise<T | undefined> => (response.ok ? await response.json() as T : undefined);

export function getCompanyAdministrationId(): string | null {
  return companyAdministrationId;
}

/**
 * Runs one company-administration call for a company, from the operation's own list (which is in no company). The
 * call reads the company as it starts, so `action` must make a single request; chain several with one call each.
 */
export function inCompany<T>(companyId: string, action: () => Promise<T>): Promise<T> {
  const previous = companyAdministrationId;
  companyAdministrationId = companyId;
  try { return action(); } finally { companyAdministrationId = previous; }
}

export const companyClosedCode = 'sipat.company_closed';
export const trainingEndedCode = 'sipat.training_ended';
const inAdministration = (): boolean => typeof window !== 'undefined' && /^\/(admin|platform)(\/|$)/.test(window.location.pathname);

export async function readError(response: Response): Promise<ApiError> {
  let message = `Não foi possível concluir a solicitação (HTTP ${response.status}).`;

  let code: string | undefined;
  let plan: CompanyPlan | undefined;
  let feature: string | undefined;
  let accessUntil: string | undefined;
  let company: string | undefined;
  try {
    const problem = (await response.json()) as { detail?: string; title?: string; code?: string; plan?: CompanyPlan; feature?: string; accessUntil?: string; company?: string };
    message = problem.detail ?? problem.title ?? message;
    code = problem.code;
    if (response.status === 403) ({ plan, feature } = problem);
    if (code === companyClosedCode) ({ accessUntil, company } = problem);
    // the server's words for an ended training are for administrators (they mention Duplicar); who is only taking it reads its own
    if (code === trainingEndedCode && !inAdministration()) message = 'Este treinamento já terminou.';
  } catch (error) {
    if (!(error instanceof SyntaxError)) {
      throw error;
    }
  }

  return new ApiError(message, response.status, code, plan, feature, accessUntil, company);
}

/** Said on the window when the server refuses a change because of the company's plan (see plans/PlanContext). */
export const planRequired = 'sipat:plan-required';
export interface PlanRefusal { plan: CompanyPlan; feature?: string }

/** Said on the window when the server refuses because the company's SIPAT is over (see access/ClosedCompanyScreen). */
export const companyClosed = 'sipat:company-closed';
export interface ClosedRefusal { accessUntil?: string; company?: string }

/** Said on the window around every change sent to the server: what a screen kept of a read is stale (see collaborators/companyPeople). */
export const written = 'sipat:written';
const sayWritten = () => { if (typeof window !== 'undefined') window.dispatchEvent(new Event(written)); };

/** A token asked on a stuck mobile network gives up, so the writes waiting for it fail and retry instead of hanging. */
const ANTIFORGERY_TIMEOUT_MS = 15_000;

async function getAntiforgeryToken(): Promise<string> {
  const response = await fetch('/api/identity/antiforgery', {
    credentials: 'include',
    signal: typeof AbortSignal.timeout === 'function' ? AbortSignal.timeout(ANTIFORGERY_TIMEOUT_MS) : undefined,
    headers: { Accept: 'application/json' },
  });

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

const antiforgeryRejectionTitle = 'Token antifalsificação inválido.';

async function isAntiforgeryRejection(response: Response): Promise<boolean> {
  if (response.status !== 400 || typeof response.clone !== 'function') return false;
  try {
    const problem = (await response.clone().json()) as { title?: string };
    return problem?.title === antiforgeryRejectionTitle;
  } catch {
    return false;
  }
}

export async function request(
  path: string,
  init: RequestInit = {},
): Promise<Response> {
  const method = (init.method ?? 'GET').toUpperCase();
  const headers = new Headers(init.headers);
  headers.set('Accept', 'application/json');
  const company = path.startsWith('/api/admin/chat/') && chatCompanyId ? chatCompanyId : path.startsWith('/api/admin/') ? adminCompany()
    : path.startsWith('/api/tenant/branding') || path.startsWith('/api/tenant/certificate-template') ? companyAdministrationId : null;
  if (company) headers.set('X-Sipat-Company', company);
  // the operation names the partner it sees as on the partner's reads only: the server refuses it on anything else
  if (seeingPartner && method === 'GET' && path.startsWith('/api/partner/')) headers.set('X-Sipat-Partner', seeingPartner);

  const writes = method !== 'GET' && method !== 'HEAD' && method !== 'OPTIONS';
  if (writes) {
    headers.set('X-CSRF-TOKEN', await currentAntiforgeryToken());
  }

  if (
    init.body &&
    !headers.has('Content-Type') &&
    !(typeof FormData !== 'undefined' && init.body instanceof FormData)
  ) {
    headers.set('Content-Type', 'application/json');
  }

  const send = async (): Promise<Response> => {
    try {
      return await fetch(path, {
        ...init,
        method,
        credentials: 'include',
        headers: new Headers(headers),
      });
    } catch (error) {
      reportFailedRequest(method, path, error);
      throw error;
    }
  };
  // before and after: a read made while the change was on its way may have the old answer
  if (writes) sayWritten();
  let response = await send().finally(() => { if (writes) sayWritten(); });

  // The token is tied to the signed-in person: after a login, logout or expired session it is stale.
  // Fetch a fresh one and send once more.
  if (writes && await isAntiforgeryRejection(response)) {
    cachedAntiforgeryToken = null;
    headers.set('X-CSRF-TOKEN', await currentAntiforgeryToken());
    response = await send().finally(sayWritten);
  }

  if (response.status >= 500) reportFailedRequest(method, path, response.status);
  if (!response.ok) {
    const error = await readError(response);
    // only for what someone tried to do: a page that merely reads what it has not shows its own locked face
    if (writes && error.plan) window.dispatchEvent(new CustomEvent<PlanRefusal>(planRequired, { detail: { plan: error.plan, feature: error.feature } }));
    // a session that was open when the SIPAT ended: the portal shows the closed screen, or reads the term again
    if (error.code === companyClosedCode) window.dispatchEvent(new CustomEvent<ClosedRefusal>(companyClosed, { detail: { accessUntil: error.accessUntil, company: error.company } }));
    throw error;
  }

  return response;
}

export async function requestJson<T>(path: string, init?: RequestInit): Promise<T> {
  const value = await (await request(path, init)).json() as T;
  // in a company's editor the links the server gives (cover, video file) go to the company's own routes
  return path.startsWith(`${trainingEditor}/`) ? companyEditorLinks(value) : value;
}

export const platformCatalog = '/api/platform/catalog';
export const trainingEditor = '/api/admin/training-editor';

/**
 * The links of the operation's catalog (cover, video file) as the company's own routes. The operation inside a
 * company keeps the catalog's links: an <img> or a <video> cannot send the company header the admin routes ask for.
 * The partner's manager has no catalog: its company goes by a cookie on the admin routes (partners/partnerMode).
 */
export function companyEditorLinks<T>(value: T): T {
  if (adminCompany() && !partnerActing()) return value;
  return JSON.parse(JSON.stringify(value).replaceAll(`${platformCatalog}/`, `${trainingEditor}/`)) as T;
}

/**
 * The other way round: links the server already gave as the company's own routes (cover, video file), back to the
 * catalog's for the operation inside a company, whose <img> and <video> cannot send the company header.
 */
export function operationCatalogLinks<T>(value: T): T {
  if (!adminCompany() || partnerActing()) return value;
  return JSON.parse(JSON.stringify(value).replaceAll(`${trainingEditor}/videos/`, `${platformCatalog}/videos/`)) as T;
}

export async function primeAntiforgeryToken(): Promise<void> {
  try {
    await currentAntiforgeryToken();
  } catch {
    // The measurement must never disturb the video.
  }
}

/**
 * The header that runs one company-administration call for the company the platform operator is looking at, without
 * switching the whole portal into that company (the server accepts it only from the operator, on the platform host).
 */
export const forCompany = (companyId?: string): HeadersInit | undefined =>
  companyId ? { 'X-Sipat-Company': companyId } : undefined;
export let chatCompanyId: string | null = null;
/** The company whose chat the operation is reading on its own chat page (null: none). Only the chat's calls follow it. */
export function readChatOfCompany(companyId: string | null): void { chatCompanyId = companyId; }
export const json = (method: string, body?: unknown): RequestInit => ({ method, body: JSON.stringify(body ?? {}) });

/** True while the operation is working inside a company (its chat is that company's). */
export function isInsideCompany(): boolean { return adminCompany() !== null; }
