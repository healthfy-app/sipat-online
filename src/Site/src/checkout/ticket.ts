/**
 * The ticket of the order being paid: the secret that opens it, with no account and no password. The e-mail brings it after
 * the # of the address, which no server sees; it leaves the address before anything counts the page, and stays on this
 * device until the portal exists, so that closing the page while the Pix is paid loses nothing.
 */
export const orderPage = '/pedido';

const name = 'sipat-pedido';
/** For a browser that keeps nothing: the ticket lasts while the page is open. */
let current: string | null = null;

export function keepTicket(ticket: string) {
  current = ticket;
  try { localStorage.setItem(name, ticket); } catch { /* the page itself still holds it */ }
}

export function ticket(): string | null {
  try { return current ?? localStorage.getItem(name); } catch { return current; }
}

/** The page goes on showing the order; the next visit starts with none. */
export function forgetTicket() {
  try { localStorage.removeItem(name); } catch { /* nothing was kept */ }
}

/**
 * The ticket of a link to the checkout (renovar= of a renewal, parceiro= of a partner). It comes after the #, which no
 * server sees; links sent before carry it in the query.
 */
export const linkTicket = (search: string, hash: string, name: 'renovar' | 'parceiro') =>
  new URLSearchParams(hash.slice(1)).get(name) ?? new URLSearchParams(search).get(name);

/** Takes the ticket out of the address the e-mail opened. Runs before the app starts. */
export function takeTicketFromAddress() {
  const { pathname, hash } = window.location;
  if (pathname !== orderPage || hash.length < 2) return;
  keepTicket(hash.slice(1));
  window.history.replaceState(window.history.state, '', pathname);
}
