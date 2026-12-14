import { json, requestJson } from './http';

// ---------- Conta que emite os boletos do site ----------

/**
 * The PicPay account that issues the boletos, as the server tells it: never a secret. PicPay sells them apart from the
 * checkout, with credentials of their own. `canKeep` is whether the server has the key that protects one.
 */
export interface BoletoAccount {
  canKeep: boolean; connected: boolean; clientIdEnd: string | null; connectedAt: string | null;
  /** In how many days each boleto falls due. */
  dueInDays: number | null;
  /** The last answer of PicPay, the last boleto it issued, and its last failure: it did not answer, refused the account, or did not issue one. */
  answeredAt: string | null; chargedAt: string | null; failedAt: string | null; failure: 'Silent' | 'Refused' | 'Charge' | null;
  /** The failure still counts: PicPay did not do again what it did not do. */
  failing: boolean;
}

/** What turns the boletos on; without the credentials only the days change. `password` is the operator's own, to confirm. */
export interface BoletoTerms { clientId: string; clientSecret: string; dueInDays: number; password: string }

const address = '/api/platform/boleto-account';

export const getBoletoAccount = () => requestJson<BoletoAccount>(address);

export const turnBoletoOn = (terms: BoletoTerms) => requestJson<BoletoAccount>(address, json('PUT', terms));

/** Asks PicPay now whether it lets the account in. No boleto is issued. */
export const checkBoletoAccount = () => requestJson<BoletoAccount>(`${address}/check`, json('POST'));

export const turnBoletoOff = (password: string) => requestJson<BoletoAccount>(`${address}/off`, json('POST', { password }));
