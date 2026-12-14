import { json, requestJson } from './http';

// ---------- Empresas que entram antes de pagar ----------

/** The company's door: it waits for the operation, it is open, or the operation keeps it shut. */
export type EntryState = 'Waiting' | 'Allowed' | 'Blocked';

/** Where the money of the order is, whatever its door is. */
export type EntryPayment = 'Pending' | 'Paid' | 'Refunded';

/** A company that bought by boleto on the site and did not wait for the payment to come in. */
export interface EntryRow {
  id: string; number: string; createdAt: string;
  company: string; cnpj: string; key: string; name: string; email: string; phone: string;
  plan: string; people: number; value: number; method: 'Pix' | 'Card' | 'Boleto';
  entry: EntryState;
  /** When the door was last moved, or the password created; null before that. */
  entryAt: string | null;
  /** Null while the buyer has not created the password: the company is only born then. */
  companyId: string | null;
  payment: EntryPayment; paidAt: string | null;
  /** The operation said it was paid, and PicPay did not confirm it so far. */
  paidByHand: boolean;
  /** Paid after the operation kept it out: somebody paid and cannot come in. */
  paidAfterBlocked: boolean;
  /** The line to pay it with, its due day and the last day the bank takes it (yyyy-MM-dd). One that is `over` can no longer be paid. */
  boleto: { text: string; dueOn: string; lastDay: string | null; over: boolean } | null;
  /** The day its money was expected passed: the boleto's or, of a company that came in and then left the boleto, the day it bought. */
  overdue: boolean;
}

const address = '/api/platform/entries';

/** The newest ones, up to the last 500, and where a WhatsApp conversation opens. */
export const listEntries = () => requestJson<{ chatAddress: string; entries: EntryRow[] }>(address);

/** How many the operation has to decide about. */
export const getEntriesWaiting = () => requestJson<{ waiting: number }>(`${address}/waiting`);

/** Lets a company in, keeps it out or puts it back to wait. Its payment stays as it is. */
export const changeEntry = (id: string, entry: EntryState) => requestJson<EntryRow>(`${address}/${id}/entry`, json('PUT', { entry }));

/** Says by hand where the money is. */
export const sayEntryPayment = (id: string, payment: EntryPayment) => requestJson<EntryRow>(`${address}/${id}/payment`, json('PUT', { payment }));
