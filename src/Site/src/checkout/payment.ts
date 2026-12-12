import type { PlanName } from '../plans';

export type Method = 'pix' | 'card' | 'boleto';

export interface NewOrder {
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
  method: Method;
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
  method: 'Pix' | 'Card' | 'Boleto';
  /** The gateway's page of the charge, where a card is typed. */
  pageUrl: string | null;
  boletoUrl: string | null;
  pixCode: string | null;
}

/** Whether the platform can charge, and whether it does so in the gateway's test environment. */
export interface PaymentsState { on: boolean; test: boolean }

/** What the server refused, in the words it says to the buyer. */
export class OrderError extends Error {
  readonly code: string;
  constructor(code: string, message: string) {
    super(message);
    this.code = code;
  }
}

/** The names the ways to pay go by in the funnel (lib/funnel.ts). */
export const methodNames: Record<Method, string> = { pix: 'pix', card: 'cartao', boleto: 'boleto' };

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
export const paymentsState = () => send<PaymentsState>('/payments').catch((): PaymentsState => ({ on: false, test: false }));
export const placeOrder = (order: NewOrder) => send<Order>('/orders', order);
/** With `check` the server asks the gateway again, for a payment whose notice has not arrived. */
export const readOrder = (ticket: string, check = false) => send<Order>('/orders/status', { ticket, check });
export const changeMethod = (ticket: string, method: Method) => send<Order>('/orders/method', { ticket, method });
export const activateOrder = (ticket: string, password: string, key?: string) => send<Order>('/orders/activate', { ticket, password, key });
