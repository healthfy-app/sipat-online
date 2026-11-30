/**
 * What the person has filled in, kept while the tab is open: a reload, a call, or the phone closing the page for memory
 * does not make anyone start over. Never the password. It is only of this tab, "Cadastrar outra pessoa" erases it, and
 * so does being left halfway: whoever picks the device up next does not see the form, nor the picture, of someone else.
 */
export interface Draft {
  name: string; registration: string; email: string; phone: string; unitId: string | null; sectorId: string | null;
  /** The framed picture, as a data address of the JPEG that will be sent. */
  picture: string | null;
}

/** How long something left halfway stays. */
export const KEEP_FOR = 15 * 60_000;

export const emptyDraft: Draft = { name: '', registration: '', email: '', phone: '', unitId: null, sectorId: null, picture: null };

/** The form was sent: what the waiting screen needs to ask how it stands, and to come back after a reload. */
export interface Sent { receipt: string; login: string; name: string; unit: string | null; sector: string | null }

const draftKey = (key: string) => `sipat:signup:draft:${key}`;
const sentKey = (key: string) => `sipat:signup:sent:${key}`;
/** Someone already signed up another person here: the device is shared. */
const sharedKey = 'sipat:signup:shared';

function read<T>(name: string): T | null {
  try { return JSON.parse(sessionStorage.getItem(name) ?? 'null') as T | null; } catch { return null; }
}
function write(name: string, value: unknown): void {
  try {
    if (value === null) sessionStorage.removeItem(name);
    else sessionStorage.setItem(name, JSON.stringify(value));
  } catch { /* no storage, or full: it lasts while the page is open */ }
}

export function readDraft(key: string): Draft {
  const kept = read<{ at: number; draft: Partial<Draft> }>(draftKey(key));
  if (kept?.draft && Date.now() - kept.at < KEEP_FOR) return { ...emptyDraft, ...kept.draft };
  write(draftKey(key), null);
  return emptyDraft;
}
export const keepDraft = (key: string, draft: Draft): void => write(draftKey(key), { at: Date.now(), draft });
export const readSent = (key: string): Sent | null => read<Sent>(sentKey(key));
export const keepSent = (key: string, sent: Sent): void => write(sentKey(key), sent);
export const forget = (key: string): void => { write(draftKey(key), null); write(sentKey(key), null); };
export const isSharedDevice = (): boolean => read<boolean>(sharedKey) === true;
export const markSharedDevice = (): void => write(sharedKey, true);
