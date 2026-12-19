import type { PlanName, PriceValues } from '../plans';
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
  /** Another SIPAT of a company that exists: the ticket the company's panel gave. The server then takes the name and the address from the company. */
  renewalTicket?: string;
  /** A new company of a partner: the ticket the partner's panel gave. The server then charges the partner's table and makes the company the partner's. */
  partnerTicket?: string;
}

/** What the checkout of a renewal starts from: the company and its address, which stay as they are, and who may be buying. */
export interface Renewal {
  company: string;
  key: string;
  /** Who bought last, or the administrator who asked for the link, when the company never bought on the site. */
  cnpj: string | null;
  name: string | null;
  email: string | null;
  /** The partner's table, which only comes when the company is of a partner: it is what this purchase is charged at. */
  prices?: PriceValues | null;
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
  /** How the buyer chose to pay. */
  method: 'Pix' | 'Card' | 'Boleto';
  /** Where the card is typed: the page of the gateway, which charges it. */
  pageUrl: string | null;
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
  /** Another SIPAT of a company that already had its portal: there is no password to create. */
  renewal: boolean;
  /** The last open day a renewal gave the company, aaaa-mm-dd; null for any other order, or while the server has not given one. */
  renewedUntil: string | null;
}

/** Whether the platform can charge, and by what. "test" is the gateway's test environment, where no money moves. */
export interface PaymentsState { on: boolean; pix: boolean; boleto: boolean; card: boolean; test: boolean }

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
export const paymentsState = () => send<PaymentsState>('/payments').catch((): PaymentsState => ({ on: false, pix: false, boleto: false, card: false, test: false }));
/** An id for a new purchase. Safari before 15.4 has no randomUUID, and its buyers pay too. */
export const newRequest = () => crypto.randomUUID?.() ?? '10000000-1000-4000-8000-100000000000'.replace(/[018]/g, digit =>
  (Number(digit) ^ (crypto.getRandomValues(new Uint8Array(1))[0] & (15 >> (Number(digit) / 4)))).toString(16));
/** The order comes back with what to pay: the code of the Pix, the boleto, or the page where the card is typed. */
export const placeOrder = (order: NewOrder, method: Way) => send<Order>('/orders', { ...order, method });
/** With `check` the server asks the gateway again, for a payment whose notice has not arrived. */
export const readOrder = (ticket: string, check = false) => send<Order>('/orders/status', { ticket, check });
/** The order paid another way, or by a new charge when the one there has ended; while it can still be paid, the same one comes back. */
export const chargeBy = (ticket: string, method: Way) => send<Order>('/orders/method', { ticket, method });
/** The boleto's PDF. */
export const boletoFile = async (ticket: string) => (await ask('/orders/boleto', { ticket })).blob();
export const activateOrder = (ticket: string, password: string, key?: string) => send<Order>('/orders/activate', { ticket, password, key });

/** The company and the buyer a renewal link points to; a link that has ended is refused with its own words. */
export const readRenewal = (ticket: string) => send<Renewal>('/orders/renewal', { ticket });
/** The partner a purchase link of a partner's panel is of, and the table it buys at; a link that has ended is refused. */
export const readPartnerPurchase = (ticket: string) => send<{ partner: string; prices: PriceValues }>('/orders/partner', { ticket });
/** Whether a company with this CNPJ already exists. Only a notice depends on it, so a failure is the same as not knowing. */
export const isKnownCompany = (cnpj: string) => send<{ known: boolean }>('/orders/known-company', { cnpj }).then(answer => answer.known, () => false);
