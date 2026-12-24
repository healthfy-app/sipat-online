// What an order, as it stands, asks of the page: what is said of it, what is offered and how often it is looked at again.

import { isShut } from '../Door';
import type { Order } from '../payment';

/** How often the page asks whether something changed: a Pix or a card enters in seconds, the bank takes days and the operation, minutes. */
const soon = 5_000;
const later = 30_000;

/** What the page says of an order: while it is the same, what the buyer was told holds; when it changes, a heading says so. */
export const stateOf = (order: Order) =>
  [order.status, order.entry, order.opened, order.renewal, order.renewedUntil, order.method, order.pageUrl, order.pixCode, order.boleto?.line, order.boleto?.over].join();

/** A renewal the operation kept out: the server keeps the company closed, paid or not, until the operation lets it in. */
export const isHeld = (order: Order) => order.renewal && order.entry === 'Blocked';

/** An order with nothing to pay it with: what the page offers comes from the ways there are. */
export const asksForAWay = (order: Order) => order.status === 'Pending' && ((order.method === 'Card' && !order.pageUrl) || (order.method === 'Boleto' && (order.boleto?.over ?? true)));

/** Whether something is still to happen without the buyer doing anything on the page, and how often it is worth asking. */
export function waitingFor(order: Order | null) {
  // a renewal has no portal to wait for: the company is there, and what it waits for is the payment
  const shut = order !== null && !order.renewal && isShut(order);
  // a renewal kept out is told when the operation lets it in, paid or not
  const held = order !== null && isHeld(order);
  const waiting = order?.status === 'Pending' || shut || held;
  const pace = order?.status === 'Pending' && order.method !== 'Boleto' ? soon : later;
  return { waiting, pace };
}

/** The parts the order's page has for this order. */
export function partsOf(order: Order) {
  const shut = !order.renewal && isShut(order);
  const held = isHeld(order);
  const pays = order.status === 'Pending';
  const opened = !order.renewal && order.opened && !shut;
  const renewed = order.renewal && !held && (order.status === 'Paid' || order.status === 'Active' || order.entry === 'Allowed');
  const creates = !order.renewal && !order.opened && !shut && (order.status === 'Paid' || (pays && order.entry !== 'None'));
  return { shut, held, pays, opened, renewed, creates };
}
