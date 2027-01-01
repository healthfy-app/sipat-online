import { json, requestJson } from './http';
import { queryString } from './query';

// ---------- Empresas que entram antes de pagar ----------

/** The company's door: it waits for the operation, it is open, or the operation keeps it shut. */
export type EntryState = 'Waiting' | 'Allowed' | 'Blocked';

/** Where the money of the order is, whatever its door is. */
export type EntryPayment = 'Pending' | 'Paid' | 'Refunded';

/** The company that already has the CNPJ of an order. */
export interface KnownCompany { id: string; name: string }

/** An order of the site as the operation reads it, the same in its list of sales and in Pendentes. */
export interface EntryRow {
  id: string; number: string; createdAt: string;
  company: string; cnpj: string; key: string; name: string; email: string; phone: string;
  plan: string; people: number; value: number; method: 'Pix' | 'Card' | 'Boleto';
  status: 'Pending' | 'Paid' | 'Active' | 'Refunded';
  /** The operation let the company in, paid or not. */
  letIn: boolean;
  /** The operation has not let it in: with it paid, the buyer did not get the link to create the password. */
  keptOut: boolean;
  /** When its boleto falls due (yyyy-MM-dd); null without one. */
  dueOn: string | null;
  entry: EntryState;
  /** When the door was last moved, or the password created; null before that. */
  entryAt: string | null;
  /** Null while the buyer has not created the password: the company is only born then. */
  companyId: string | null;
  /** Another SIPAT of a company that exists: it never opens a portal of its own. */
  renewal: boolean;
  /** The company that already has this CNPJ, when the order did not come as its renewal. */
  knownCompany: KnownCompany | null;
  payment: EntryPayment; paidAt: string | null;
  /** The operation said it was paid, and Asaas did not confirm it so far. */
  paidByHand: boolean;
  /** Paid after the operation kept it out: somebody paid and cannot come in. */
  paidAfterBlocked: boolean;
  /** The line to pay it with, its due day and the last day the bank takes it (yyyy-MM-dd). One that is `over` can no longer be paid. */
  boleto: { text: string; dueOn: string; lastDay: string | null; over: boolean } | null;
  /** The day its money was expected passed: the boleto's or, of a company that came in and then left the boleto, the day it bought. */
  overdue: boolean;
}

const address = '/api/platform/entries';

/** The lists of Pendentes: to decide about or owing, in and paid, out. */
export type EntryGroup = 'Pending' | 'Settled' | 'Closed';

/** The numbers of the top that are a part of the pending ones: to decide about now, owing in time, owing late. */
export type EntryFigure = 'Ready' | 'Due' | 'Late';

/** How many entries there are in each place, among the ones the search finds. */
export interface EntryCounts { deciding: number; owing: number; settled: number; closed: number }

/** The numbers at the top, of all the entries, whatever was searched. */
export interface EntryNumbers {
  ready: number; unready: number; settled: number;
  due: { count: number; value: number }; late: { count: number; value: number };
}

/** A page of the entries, where a WhatsApp conversation opens, and the numbers around the list. */
export interface EntryPage {
  chatAddress: string; items: EntryRow[]; offset: number; limit: number; totalCount: number;
  counts: EntryCounts; numbers: EntryNumbers;
}

export const listEntries = (asked: {
  offset: number; limit: number; group?: EntryGroup; search?: string; companyId?: string; /** Only what this number counts. */ figure?: EntryFigure;
}) => requestJson<EntryPage>(`${address}${queryString(asked)}`);

/** How many the operation has to decide about. */
export const getEntriesWaiting = () => requestJson<{ waiting: number }>(`${address}/waiting`);

/** Lets a company in, keeps it out or puts it back to wait. Its payment stays as it is. */
export const changeEntry = (id: string, entry: EntryState) => requestJson<EntryRow>(`${address}/${id}/entry`, json('PUT', { entry }));

/** Says by hand where the money is. */
export const sayEntryPayment = (id: string, payment: EntryPayment) => requestJson<EntryRow>(`${address}/${id}/payment`, json('PUT', { payment }));

/** The operation makes an order another SIPAT of a company that already exists; the company the order created, if any, is turned off. */
export const joinOrderToCompany = (orderId: string, companyId: string) => requestJson<EntryRow>(`${address}/${orderId}/join/${companyId}`, json('POST'));
