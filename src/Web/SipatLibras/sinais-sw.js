// The signs the avatar asks for, handed to it from the browser. The dictionary sends each sign with nothing that lets
// the browser keep it, so the avatar asked for every sign again, over a second each, in the middle of the sentence.
// Here each sign is kept the first time (the player also puts the next seconds' signs here, before they are needed)
// and comes from the browser after that. It answers only for the avatar's page (/libras/avatar/) and only for signs:
// ours (/libras/sinais/) and the government's dictionary.
const shelf = 'libras-sinais-v1';

self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', event => event.waitUntil(self.clients.claim()));

self.addEventListener('fetch', event => {
  const request = event.request;
  if (request.method !== 'GET') return;
  const url = new URL(request.url);
  const sign = (url.origin === self.location.origin && url.pathname.startsWith('/libras/sinais/'))
    || (url.hostname === 'dicionario2.vlibras.gov.br' && url.pathname.startsWith('/static/BUNDLES/'));
  if (!sign) return;
  event.respondWith((async () => {
    const kept = await caches.open(shelf);
    const known = await kept.match(request.url);
    if (known) return known;
    const answer = await fetch(request.url, { mode: 'cors', credentials: 'omit' });
    if (answer.ok) event.waitUntil(kept.put(request.url, answer.clone()));
    return answer;
  })().catch(() => fetch(request)));
});
