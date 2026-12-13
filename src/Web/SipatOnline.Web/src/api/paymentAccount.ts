import { json, requestJson } from './http';

// ---------- Conta que recebe os pagamentos do site ----------

/** On what terms the site takes a card: the CNPJ of the account, the end of PicPay's token for the browser, and in how many months it splits. */
export interface CardTerms { merchant: string; tokenEnd: string; installments: number }

/** The PicPay account as the server tells it: never a secret. `canKeep` is whether the server has the key that protects one. */
export interface PaymentAccount {
  canKeep: boolean; connected: boolean; test: boolean; clientIdEnd: string | null; connectedAt: string | null;
  /** Null while the site charges by Pix alone. */
  card: CardTerms | null;
  /** The last notice of PicPay, its last answer, the last charge it made, and its last failure: it did not answer, refused the account, or did not charge. */
  noticeAt: string | null; answeredAt: string | null; chargedAt: string | null; failedAt: string | null; failure: 'Silent' | 'Refused' | 'Charge' | null;
  /** The failure still counts: PicPay did not do again what it did not do. */
  failing: boolean;
}

/** What PicPay's panel gives; `password` is the operator's own, to confirm. */
export interface PaymentCredentials { clientId: string; clientSecret: string; noticeToken: string; test: boolean; password: string }

const address = '/api/platform/payment-account';

export const getPaymentAccount = () => requestJson<PaymentAccount>(address);

export const connectPaymentAccount = (credentials: PaymentCredentials) => requestJson<PaymentAccount>(address, json('PUT', credentials));

/** Asks PicPay now whether it lets the account in. Nothing is charged. */
export const checkPaymentAccount = () => requestJson<PaymentAccount>(`${address}/check`, json('POST'));

export const turnCardOn = (terms: { merchant: string; token: string; installments: number; password: string }) =>
  requestJson<PaymentAccount>(`${address}/card`, json('PUT', terms));

export const turnCardOff = (password: string) => requestJson<PaymentAccount>(`${address}/card/off`, json('POST', { password }));

export const disconnectPaymentAccount = (password: string) => requestJson<PaymentAccount>(`${address}/disconnect`, json('POST', { password }));
