import { forgetAntiforgeryToken } from './antiforgery';
import { ApiError } from './apiError';
import { adminCompany, companyAdministrationId, forgetBoot, okJson, request, requestJson, takeBoot } from './http';

export interface TenantBranding {
  tenantKey: string;
  tenantName: string;
  logoReference: string | null;
  primaryColor: string;
  secondaryColor: string;
  bannerReference?: string | null;
  /** The address is the operation's own, whatever look came with it (the operator inside a company gets the company's). */
  platformPortal?: boolean;
  /** The address is a partner's own (a reseller of SIPAT Online), not a company's. */
  partnerPortal?: boolean;
  /** The company has the 3D character on, as every company starts; the operation turns it off, and each person's character stands still. */
  avatar3d?: boolean;
}

/** What an account is in a company: each level is above the ones before it, and everyone is also a collaborator. */
export type CompanyLevel = 'Collaborator' | 'Coordinator' | 'Administrator' | 'Operation';
/** What whoever is signed in may do about an account: nothing, see it, correct its record, change the account itself. Each brings the ones before it. */
export type AccountPower = 'None' | 'See' | 'Record' | 'Account';
export interface CoordinatedUnit { id: string; name: string }

export interface IdentitySession {
  id: string;
  loginIdentifier: string;
  displayName: string;
  /** The company's last open day (yyyy-MM-dd), once it has passed: the SIPAT is over. */
  closedUntil?: string | null;
  level: CompanyLevel;
  /** The units they coordinate; none for who reaches the whole company, or nobody. */
  coordinates: CoordinatedUnit[];
  /** What they may do, as the server says it: the pages ask this, and know nothing of levels. */
  can: {
    /** Takes the trainings. */
    learn: boolean;
    /** Administrates the company, or at least one unit of it. */
    manage: boolean;
    wholeCompany: boolean;
    /** Chooses who coordinates each unit. */
    delegate: boolean;
    /** Is of SIPAT Online. */
    operate: boolean;
    /** Manages a partner of SIPAT Online and, inside its companies, administers them. */
    resell?: boolean;
  };
  /** Where the video files come from: the address of the storage, or null when our own server hands them over. */
  videoStorageOrigin?: string | null;
}

export interface LearningPlaybackSession {
  url: string;
  contentType: string | null;
  expiresAt: string;
  sessionId: string;
  isDevelopmentDemo: boolean;
  /** `fallbackUrl`: the same file through our server, for a network that does not reach the storage `url` points to. */
  sources?: { url: string; quality: '1080p' | '720p' | '480p' | null; fallbackUrl?: string | null }[];
  /** The subtitles the video has, one per language ("pt-BR" first); absent or empty: none yet. */
  captions?: { url: string; language: string; label: string }[];
  /** The dubbed sound the video has, one audio file per language; absent or empty: only the original. */
  audioTracks?: { url: string; language: string; label: string; fallbackUrl?: string | null }[];
  /** Where the signs of Libras of the video are, when it has them. */
  signLanguageUrl?: string | null;
}

export async function getTenantBranding(): Promise<TenantBranding> {
  // the answer started with the page, unless the operator is inside a company (that one is asked with its header)
  const early = companyAdministrationId ? undefined : await takeBoot('branding', okJson<TenantBranding>);
  if (early) return early;
  // the same address answers as the operation or as the company the operator is inside (by a header): a copy kept by
  // the browser of one must never be served as the other
  return requestJson<TenantBranding>('/api/tenant/branding', { cache: 'no-store' });
}

export interface TenantAppearanceData {
  primaryColor: string;
  secondaryColor: string;
  logoBase64?: string | null;
  removeLogo?: boolean;
  bannerBase64?: string | null;
  removeBanner?: boolean;
}

/**
 * A file of the company as an address an image or a new tab can open. The operator inside a company reaches it by a
 * header, which neither can send: the file is fetched here and handed over as a local address.
 */
export async function companyFileAddress(path: string): Promise<string> {
  if (!adminCompany()) return path;
  return URL.createObjectURL(await (await request(path)).blob());
}

export function saveTenantAppearance(data: TenantAppearanceData): Promise<TenantBranding> {
  return requestJson<TenantBranding>('/api/tenant/branding/appearance', {
    method: 'PUT',
    body: JSON.stringify(data),
  });
}
/**
 * Inside a company of the partner its manager administers it as a whole: the session, read on the partner's address,
 * knows no company, and the server's list says what each page may do there.
 */
const inPartnerCompany = (session: IdentitySession | null): IdentitySession | null => (session?.can.resell && companyAdministrationId
  ? { ...session, can: { ...session.can, manage: true, wholeCompany: true, delegate: false, learn: false } } : session);

/** `public/boot.js` reads it: on a device where someone who learns is signed in, the home is asked right with the page. */
const learnsKey = 'sipat:learns';
function noteLearner(session: IdentitySession | null) {
  try {
    if (session?.can.learn) localStorage.setItem(learnsKey, '1');
    else localStorage.removeItem(learnsKey);
  } catch { /* no storage: the home waits for the session */ }
}

/** `public/boot.js` reads it: whose portal opened last on this device (app/portals.tsx), so that its code comes with the page. */
export const portalKey = 'sipat:portal';

/** What the pages keep on the device about one person, to open at once: it leaves with them (a shared phone). */
const personalCopies = ['sipat:learning-home:', 'sipat:my-photo:', 'sipat:my-draws:', learnsKey, portalKey];
function forgetPersonalCopies() {
  try {
    Object.keys(localStorage)
      .filter(key => personalCopies.some(start => key.startsWith(start)))
      .forEach(key => localStorage.removeItem(key));
  } catch { /* no storage: nothing was kept */ }
}

export async function getSession(platform = false): Promise<IdentitySession | null> {
  const session = await askSession(platform);
  if (!platform) noteLearner(session);
  return session;
}

async function askSession(platform: boolean): Promise<IdentitySession | null> {
  if (!platform) {
    // null: nobody signed in; undefined: no early answer, ask now
    const early = await takeBoot<IdentitySession | null>('session', async response => (response.status === 401 ? null : okJson<IdentitySession>(response)));
    if (early !== undefined) return inPartnerCompany(early);
  }
  try {
    return inPartnerCompany(await requestJson<IdentitySession>(
      platform ? '/api/platform/identity/session' : '/api/identity/session',
    ));
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      return null;
    }

    throw error;
  }
}

export async function signIn(
  loginIdentifier: string,
  password: string,
  platform = false,
): Promise<void> {
  await request(platform ? '/api/platform/identity/login' : '/api/identity/login', {
    method: 'POST',
    body: JSON.stringify({ loginIdentifier, password }),
  });
  // the token is tied to who is signed in
  forgetAntiforgeryToken();
}

export async function signOut(platform = false): Promise<void> {
  try {
    await request(platform ? '/api/platform/identity/logout' : '/api/identity/logout', {
      method: 'POST',
    });
  } catch (error) {
    // no session to end: they are out already
    if (!(error instanceof ApiError && error.status === 401)) throw error;
  } finally {
    forgetAntiforgeryToken();
    forgetBoot();
    forgetPersonalCopies();
  }
}
