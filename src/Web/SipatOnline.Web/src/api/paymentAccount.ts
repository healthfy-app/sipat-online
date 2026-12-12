import { json, requestJson } from './http';

// ---------- Conta que recebe os pagamentos do site ----------

/** The PicPay account as the server tells it: never a secret. `canKeep` is whether the server has the key that protects one. */
export interface PaymentAccount {
  canKeep: boolean; connected: boolean; test: boolean; clientIdEnd: string | null; connectedAt: string | null;
}

/** What PicPay's panel gives; `password` is the operator's own, to confirm. */
export interface PaymentCredentials { clientId: string; clientSecret: string; noticeToken: string; test: boolean; password: string }

const address = '/api/platform/payment-account';

export const getPaymentAccount = () => requestJson<PaymentAccount>(address);

export const connectPaymentAccount = (credentials: PaymentCredentials) => requestJson<PaymentAccount>(address, json('PUT', credentials));

export const disconnectPaymentAccount = (password: string) => requestJson<PaymentAccount>(`${address}/disconnect`, json('POST', { password }));
