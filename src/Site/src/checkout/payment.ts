import type { PlanName } from '../plans';

export interface NewOrder {
  /** The same for every try of one purchase: the server answers a repeated one with the order it already made. */
  request: string;
  plan: PlanName;
  people: number;
  /** The price on the screen: the server charges its own, and refuses the order when the two differ. */
  value: number;
  cnpj: string;
  company: string;
  key: string;
  name: string;
  email: string;
  phone: string;
}

/** An order as the server tells it to whoever holds its ticket. */
export interface Order {
  ticket: string;
  number: string;
  status: 'Pending' | 'Paid' | 'Active' | 'Refunded';
  plan: PlanName;
  people: number;
  value: number;
  company: string;
  key: string;
  email: string;
  /** How the buyer chose to pay. A card has no charge of its own until it is typed. */
  method: 'Pix' | 'Card' | 'Boleto';
  /** The Pix to read or to copy. */
  pixCode: string | null;
  /** A card was sent and its answer is still to come: nothing else pays the order in the meantime. */
  confirming: boolean;
}

/**
 * What the site needs to take a card typed on it: the store at the gateway (its CNPJ), the token that lets a browser hand
 * the gateway a card, and in how many months a purchase may be split. None of it is a secret.
 */
export interface CardTerms { merchant: string; token: string; installments: number }

/**
 * Whether the platform can charge, whether it does so in the gateway's test environment, and the terms of a card typed
 * on the site, when it takes one.
 */
export interface PaymentsState { on: boolean; test: boolean; card: CardTerms | null }

/** What the server refused, in the words it says to the buyer. */
export class OrderError extends Error {
  readonly code: string;
  constructor(code: string, message: string) {
    super(message);
    this.code = code;
  }
}

const path = '/api/site';

async function send<T>(address: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${path}${address}`, body === undefined ? undefined
      : { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  } catch {
    throw new OrderError('offline', 'Sem conexão com o servidor. Confira a internet e tente de novo.');
  }
  const answer = await response.json().catch(() => null) as (T & { code?: string; detail?: string }) | null;
  if (response.ok && answer) return answer;
  throw new OrderError(answer?.code ?? String(response.status), answer?.detail ?? (response.status === 429
    ? 'Muitas tentativas seguidas. Espere um minuto e tente de novo.'
    : 'Não foi possível concluir agora. Tente de novo em instantes ou fale com a gente no WhatsApp.'));
}

/** A platform that does not answer cannot charge either. */
export const paymentsState = () => send<PaymentsState>('/payments').catch((): PaymentsState => ({ on: false, test: false, card: null }));
/** An id for a new purchase. Safari before 15.4 has no randomUUID, and its buyers pay too. */
export const newRequest = () => crypto.randomUUID?.() ?? '10000000-1000-4000-8000-100000000000'.replace(/[018]/g, digit =>
  (Number(digit) ^ (crypto.getRandomValues(new Uint8Array(1))[0] & (15 >> (Number(digit) / 4)))).toString(16));
/** By Pix the order comes back with its code; by card it comes back with nothing to pay yet, and the card's own page charges it. */
export const placeOrder = (order: NewOrder, method: 'pix' | 'card') => send<Order>('/orders', { ...order, method });
/** With `check` the server asks the gateway again, for a payment whose notice has not arrived. */
export const readOrder = (ticket: string, check = false) => send<Order>('/orders/status', { ticket, check });
/** A new Pix when the one there has ended; while it can still be paid, the same one comes back. */
export const renewPix = (ticket: string) => send<Order>('/orders/method', { ticket, method: 'pix' });
/**
 * Pays with a card. What goes is the token the gateway gave this browser for the card, good for one charge within
 * minutes: the number, the date and the code never come to the site's server.
 */
export const payByCard = (ticket: string, token: string, installments: number) => send<Order>('/orders/card', { ticket, token, installments });
export const activateOrder = (ticket: string, password: string, key?: string) => send<Order>('/orders/activate', { ticket, password, key });
