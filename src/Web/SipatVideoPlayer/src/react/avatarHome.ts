/** Where an avatar is: its page (it runs in a frame and takes the signs to make as messages), and whether it is ours. */
export interface AvatarHome { origin: string; page: string; own: boolean }

/** The government's own (VLibras): used while the site has no avatar of its own to serve. */
const government: AvatarHome = { origin: 'https://vlibras.gov.br', page: 'https://vlibras.gov.br/app/unity/index.html', own: false };
/**
 * Where the government keeps the signs. They are asked at the address where the files are: the one the dictionary
 * names only redirects there, one trip more for every sign.
 */
const governmentSigns = 'https://dicionario2.vlibras.gov.br/static/BUNDLES/2018.3.1/WEBGL/BR/';
/** The names of every sign the dictionary has: it publishes the list, about 24 thousand names. */
const namesAt = 'https://dicionario2.vlibras.gov.br/bundles';
/** How long that list is waited for when the browser does not have it yet (ms). */
const namesPatienceMs = 5000;

/** Where the browser keeps the signs (Cache API); the avatar's service worker (SipatLibras/sinais-sw.js) reads it. */
const signShelf = 'libras-sinais-v1';

/**
 * The same avatar served by the site itself (the Libras service, at /libras/): its files stay in the browser. The
 * service says which avatar it has; a site without it (a developer's machine, the service stopped) answers something
 * else, and the government's is used. Nothing else is waited for here: the avatar takes seconds to come up, and they
 * start counting when this answers.
 */
let home: Promise<AvatarHome> | null = null;
export function findAvatar(): Promise<AvatarHome> {
  home ??= (async () => {
    const answer = await fetch('/libras/avatar/revision.txt', { credentials: 'omit' });
    if (!answer.ok || !/^[0-9a-f]{40}$/.test((await answer.text()).trim())) return government;
    // The service worker that hands the avatar each sign from the browser. The dictionary sends its signs with
    // nothing that lets the browser keep them, so without it every sign is asked again (over a second each), even one
    // fetched ahead. It answers for the avatar's page only, and takes that page as soon as it is up (it claims it):
    // long before the avatar, which is still being loaded, asks for its first sign.
    if ('serviceWorker' in navigator) void navigator.serviceWorker.register('/libras/avatar/sinais-sw.js', { scope: '/libras/avatar/' }).catch(() => undefined);
    return { origin: window.location.origin, page: '/libras/avatar/index.html', own: true };
  })().catch(() => { home = null; return government; });
  return home;
}

/**
 * The address the signs are asked at. Our own server keeps them too, but the dictionary may refuse our server (it
 * does, from some networks): one common sign is asked for, never from an old answer, and if it does not come the
 * avatar asks the dictionary itself, as before. Asked while the avatar loads, so it costs the avatar no time.
 */
let signsHome: Promise<string> | null = null;
export function findSigns(avatar: AvatarHome): Promise<string> {
  if (!avatar.own) return Promise.resolve(governmentSigns);
  const ownSigns = `${window.location.origin}/libras/sinais/2018.3.1/WEBGL/`;
  signsHome ??= fetch(`${ownSigns}CASA`, { credentials: 'omit', cache: 'no-store' }).then(sign => sign.ok ? ownSigns : governmentSigns).catch(() => governmentSigns);
  return signsHome;
}

function readNames(response: Response | undefined): Promise<Set<string> | null> {
  if (!response?.ok) return Promise.resolve(null);
  return response.json().then(list => Array.isArray(list) && list.length > 1000 ? new Set<string>(list) : null, () => null);
}

/**
 * The names of every sign the dictionary has. With the list, a word that has no sign gives way to the form that has
 * one; without it, the sentences go as they came. The list stays in the browser: on the next visits it comes from
 * there at once (and is asked again behind, for the visit after), instead of two seconds of waiting before the first
 * sign of every visit. A dictionary that does not answer is waited for only a moment: the signs must not depend on it.
 */
let names: Promise<Set<string> | null> | null = null;
export function signNames(): Promise<Set<string> | null> {
  names ??= (async () => {
    const shelf = typeof caches === 'undefined' ? null : await caches.open(signShelf).catch(() => null);
    const asked = fetch(namesAt, { credentials: 'omit' }).then(async response => {
      if (response.ok) await shelf?.put(namesAt, response.clone()).catch(() => undefined);
      return readNames(response);
    }).catch(() => null);
    return await readNames(await shelf?.match(namesAt).catch(() => undefined)) ?? asked;
  })();
  return Promise.race([names, new Promise<null>(resolve => { window.setTimeout(() => resolve(null), namesPatienceMs); })]);
}

/** One sign into the browser: onto the shelf the avatar's worker reads when there is one, else the browser's cache. */
export async function fetchSign(url: string, shelf: boolean): Promise<void> {
  if (!shelf || typeof caches === 'undefined') {
    await fetch(url, { credentials: 'omit' }).then(response => response.arrayBuffer());
    return;
  }
  const kept = await caches.open(signShelf);
  if (await kept.match(url)) return;
  const response = await fetch(url, { credentials: 'omit' });
  if (response.ok) await kept.put(url, response);
}
