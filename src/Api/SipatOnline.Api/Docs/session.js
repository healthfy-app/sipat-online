/**
 * What the page adds to the requests it sends. Every write needs the token of the session (see ApiAntiforgeryMiddleware):
 * it is asked for here, so nobody has to paste it.
 */
const reads = ['GET', 'HEAD', 'OPTIONS'];

async function withToken(input, init) {
  const request = new Request(input, init);
  if (!reads.includes(request.method)) {
    const answer = await fetch('/api/identity/antiforgery');
    request.headers.set('X-CSRF-TOKEN', (await answer.json()).requestToken);
  }
  return fetch(request);
}

export default { customFetch: withToken };
