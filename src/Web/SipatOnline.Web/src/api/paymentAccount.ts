import { json, requestJson } from './http';

// ---------- Conta que recebe os pagamentos do site ----------

/** How the site may be paid, and in how many days a boleto falls due. */
export interface PaymentWays { pix: boolean; boleto: boolean; card: boolean; dueInDays: number }

/** What Asaas says of the account, asked right now; null for what the key is not let to see. */
export interface PaymentStanding {
  approval: 'Approved' | 'Waiting' | 'Pending' | 'Rejected' | null;
  hasPixKey: boolean | null;
  /** The notices of payment come to this system: it registers them by itself. */
  isNotified: boolean;
}

/** The Asaas account as the server tells it: never the key. `canKeep` is whether the server has the key that protects one. */
export interface PaymentAccount {
  canKeep: boolean; connected: boolean; test: boolean; keyEnd: string | null; connectedAt: string | null;
  ways: PaymentWays | null;
  /** The last notice of Asaas, its last answer, the last charge it made, and its last failure: it did not answer, refused the key, or did not charge. */
  noticeAt: string | null; answeredAt: string | null; chargedAt: string | null; failedAt: string | null; failure: 'Silent' | 'Refused' | 'Charge' | null;
  /** The failure still counts: Asaas did not do again what it did not do. */
  failing: boolean;
  /** Only in the answers that asked Asaas: connecting and checking. */
  standing: PaymentStanding | null;
}

const address = '/api/platform/payment-account';

export const getPaymentAccount = () => requestJson<PaymentAccount>(address);

/** `password` is the operator's own, to confirm. */
export const connectPaymentAccount = (account: PaymentWays & { apiKey: string; password: string }) => requestJson<PaymentAccount>(address, json('PUT', account));

export const setPaymentWays = (ways: PaymentWays & { password: string }) => requestJson<PaymentAccount>(`${address}/ways`, json('PUT', ways));

/** Asks Asaas now whether it lets the account in, and what is missing in it. Nothing is charged. */
export const checkPaymentAccount = () => requestJson<PaymentAccount>(`${address}/check`, json('POST'));

export const disconnectPaymentAccount = (password: string) => requestJson<PaymentAccount>(`${address}/disconnect`, json('POST', { password }));
