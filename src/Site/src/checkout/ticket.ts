/**
 * The ticket of the order being paid: the secret that opens it, with no account and no password. The e-mail brings it after
 * the # of the address, which no server sees; it leaves the address before anything counts the page, and stays on this
 * device until the portal exists, so that closing the page while the Pix is paid loses nothing.
 */
export const orderPage = '/pedido';

/**
 * Where a card is typed: a document of its own (cartao/index.html), not a page of the app. It is opened by a full load,
 * so that nothing the rest of the site carries is there with the card.
 */
export const cardPage = '/cartao/';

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

/** Takes the ticket out of the address the e-mail, or the other page of the order, opened. Runs before the app starts. */
export function takeTicketFromAddress() {
  const { pathname, hash } = window.location;
  if ((pathname !== orderPage && !pathname.startsWith(cardPage)) || hash.length < 2) return;
  keepTicket(hash.slice(1));
  window.history.replaceState(window.history.state, '', pathname);
}

/**
 * From the order to the page of its card. It is another document, so the ticket travels after the #, for the browser
 * that keeps nothing between two pages: no server sees it there, and the page that arrives takes it out of the address.
 */
export const openCardPage = (ticket: string) => window.location.assign(`${cardPage}#${ticket}`);

/**
 * From the card back to the order, which takes the card's place in the history: going back from a paid order does not
 * return to a form. Without a ticket, the order's page says there is no order here.
 */
export const backToOrder = (ticket?: string) => window.location.replace(ticket ? `${orderPage}#${ticket}` : orderPage);
