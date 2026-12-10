import type { PlanName } from '../plans';

/**
 * The site is the front alone: there is no payment gateway, no provisioning and no e-mail behind it yet. While this is
 * true the checkout says it is a demonstration, charges nothing, creates no portal and lets the visitor approve the
 * payment by hand. The day the backend exists, this file is where the checkout meets it.
 */
export const demonstration = true;

export type Method = 'pix' | 'card' | 'boleto';

export interface Order {
  plan: PlanName;
  people: number;
  cnpj: string;
  company: string;
  key: string;
  name: string;
  email: string;
  phone: string;
  method: Method;
}

export interface Charge {
  /** What the bank app reads, for Pix: in the demonstration a code that pays nothing. */
  pixCode: string;
  /** How long the Pix code is good for, in minutes. */
  minutes: number;
}

/** Starts the payment of an order. In the demonstration it only waits a moment, as a gateway would. */
export async function startPayment(order: Order): Promise<Charge> {
  void order;
  await new Promise(resolve => setTimeout(resolve, 900));
  return { pixCode: 'SIPAT-ONLINE-DEMONSTRACAO-SEM-VALOR', minutes: 30 };
}
