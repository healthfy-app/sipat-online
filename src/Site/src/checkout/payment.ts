import type { PlanName } from '../plans';
import type { Way } from './ways';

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

/** The boleto of an order, as the bank registered it. Its days are written aaaa-mm-dd. */
export interface Slip {
  /** The 47 digits, which is what the bank's app takes. */
  line: string;
  /** The same, in the groups a boleto prints. */
  text: string;
  /** The 44 digits of the bar code; null for a line that has none. */
  bars: string | null;
  dueOn: string;
  /** The last day the bank takes it, which comes after the due one. */
  lastDay: string | null;
  /** The due day passed, and the bank still takes it. */
  overdue: boolean;
  /** It can no longer be paid: another has to take its place. */
  over: boolean;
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
  boleto: Slip | null;
  /**
   * Whether the company may come in before the payment. An order that had a boleto asks for it, and the operation answers;
   * for any other there is nothing to ask ("None"). It stands apart from the payment.
   */
  entry: 'None' | 'Waiting' | 'Allowed' | 'Blocked';
  /** The buyer created the password: the company exists, whether its portal is open or not. */
  opened: boolean;
  /** A card was sent and its answer is still to come: nothing else pays the order in the meantime. */
  confirming: boolean;
}

/**
 * What the site needs to take a card typed on it: the store at the gateway (its CNPJ), the token that lets a browser hand
 * the gateway a card, and in how many months a purchase may be split. None of it is a secret.
 */
export interface CardTerms { merchant: string; token: string; installments: number }

/**
 * Whether the platform can charge, and by what: the Pix, the boleto, which has an account of its own, and the terms of a
 * card typed on the site, when it takes one. "test" is the gateway's test environment, which the boleto does not have.
 */
export interface PaymentsState { on: boolean; pix: boolean; boleto: boolean; test: boolean; card: CardTerms | null }

/** What the server refused, in the words it says to the buyer. */
export class OrderError extends Error {
  readonly code: string;
  constructor(code: string, message: string) {
    super(message);
    this.code = code;
  }
}

const path = '/api/site';
const unanswered = 'Não foi possível concluir agora. Tente de novo em instantes ou fale com a gente no WhatsApp.';

async function ask(address: string, body?: unknown): Promise<Response> {
  let response: Response;
  try {
    response = await fetch(`${path}${address}`, body === undefined ? undefined
      : { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  } catch {
    throw new OrderError('offline', 'Sem conexão com o servidor. Confira a internet e tente de novo.');
  }
  if (response.ok) return response;
  const refusal = await response.json().catch(() => null) as { code?: string; detail?: string } | null;
  throw new OrderError(refusal?.code ?? String(response.status), refusal?.detail ?? (response.status === 429
    ? 'Muitas tentativas seguidas. Espere um minuto e tente de novo.'
    : unanswered));
}

async function send<T>(address: string, body?: unknown): Promise<T> {
  const answer = await (await ask(address, body)).json().catch(() => null) as T | null;
  if (answer) return answer;
  throw new OrderError('empty', unanswered);
}

/** A platform that does not answer cannot charge either. */
export const paymentsState = () => send<PaymentsState>('/payments').catch((): PaymentsState => ({ on: false, pix: false, boleto: false, test: false, card: null }));
/** An id for a new purchase. Safari before 15.4 has no randomUUID, and its buyers pay too. */
export const newRequest = () => crypto.randomUUID?.() ?? '10000000-1000-4000-8000-100000000000'.replace(/[018]/g, digit =>
  (Number(digit) ^ (crypto.getRandomValues(new Uint8Array(1))[0] & (15 >> (Number(digit) / 4)))).toString(16));
/** By Pix or by boleto the order comes back with what to pay; by card it comes back with nothing yet, and the card's own page charges it. */
export const placeOrder = (order: NewOrder, method: Way) => send<Order>('/orders', { ...order, method });
/** With `check` the server asks the gateway again, for a payment whose notice has not arrived. */
export const readOrder = (ticket: string, check = false) => send<Order>('/orders/status', { ticket, check });
/** The order paid another way, or by a new charge when the one there has ended; while it can still be paid, the same one comes back. */
export const chargeBy = (ticket: string, method: Exclude<Way, 'card'>) => send<Order>('/orders/method', { ticket, method });
/** The boleto's PDF. */
export const boletoFile = async (ticket: string) => (await ask('/orders/boleto', { ticket })).blob();
/**
 * Pays with a card. What goes is the token the gateway gave this browser for the card, good for one charge within
 * minutes: the number, the date and the code never come to the site's server.
 */
export const payByCard = (ticket: string, token: string, installments: number) => send<Order>('/orders/card', { ticket, token, installments });
export const activateOrder = (ticket: string, password: string, key?: string) => send<Order>('/orders/activate', { ticket, password, key });
