import { Ban, Check, Clock, Hourglass, LockOpen, TriangleAlert, Undo2, type LucideIcon } from 'lucide-react';
import type { EntryPayment, EntryRow, EntryState } from '@/api';
import { ago } from '@/signup/signupText';
import { brasiliaDateOf, dayLabel } from '@/access/dates';

/** Said by whatever changes who waits for the operation, so the number in the menu follows without a reload. */
export const entriesChanged = 'sipat:entries-changed';

/** A status in a word, a colour and a sign: never by the colour alone. */
export interface StatusLook { name: string; variant: 'success' | 'warning' | 'destructive' | 'neutral'; icon: LucideIcon }

/** One of the statuses the operation may put, with what it means or why it cannot be put now. */
export interface StatusChoice<Value extends string> { value: Value; look: StatusLook; says: string; refused?: string }

const entryLooks: Record<EntryState, StatusLook> = {
  Waiting: { name: 'Aguardando', variant: 'warning', icon: Hourglass },
  Allowed: { name: 'Liberada', variant: 'success', icon: LockOpen },
  Blocked: { name: 'Bloqueada', variant: 'destructive', icon: Ban },
};
const paymentLooks: Record<EntryPayment, StatusLook> = {
  Pending: { name: 'Pendente', variant: 'warning', icon: Clock },
  Paid: { name: 'Pago', variant: 'success', icon: Check },
  Refunded: { name: 'Devolvido', variant: 'neutral', icon: Undo2 },
};
const expired: StatusLook = { name: 'Vencido', variant: 'destructive', icon: TriangleAlert };
const late: StatusLook = { ...expired, name: 'Em atraso' };

export const entryLook = (row: EntryRow) => entryLooks[row.entry];

/** Past its day it is still a pending payment, and only looks late: a boleto expires, and a Pix or a card has no day of its own. */
export const paymentLook = (row: EntryRow) => (!row.overdue ? paymentLooks[row.payment] : row.boleto ? expired : late);

export const entryChoices: StatusChoice<EntryState>[] = [
  { value: 'Waiting', look: entryLooks.Waiting, says: 'O portal espera a sua decisão' },
  { value: 'Allowed', look: entryLooks.Allowed, says: 'A empresa entra e usa o portal' },
  { value: 'Blocked', look: entryLooks.Blocked, says: 'Ninguém da empresa entra' },
];

export function paymentChoices(row: EntryRow): StatusChoice<EntryPayment>[] {
  // what Asaas confirmed is a fact: its next round would say it again
  const confirmed = row.paidAt !== null && !row.paidByHand;
  return [
    { value: 'Pending', look: paymentLooks.Pending, says: 'O dinheiro ainda não entrou', refused: confirmed ? 'O Asaas confirmou que foi pago' : undefined },
    { value: 'Paid', look: paymentLooks.Paid, says: 'O dinheiro já entrou' },
    { value: 'Refunded', look: paymentLooks.Refunded, says: 'O dinheiro voltou para quem comprou', refused: row.payment === 'Pending' ? 'Só depois de pago' : undefined },
  ];
}

/** Where a company is on the screen: the operation has to decide about it, it came in and owes, it came in and paid, or it is out. */
export type EntryPlace = 'deciding' | 'owing' | 'settled' | 'closed';

export function placeOf(row: EntryRow): EntryPlace {
  if (row.paidAfterBlocked) return 'deciding';
  if (row.entry === 'Blocked' || row.payment === 'Refunded') return 'closed';
  if (row.entry === 'Waiting') return 'deciding';
  return row.payment === 'Paid' ? 'settled' : 'owing';
}

/** Whether there is somebody at the door now: one who has not created the password yet has no portal to come into. */
export const isReady = (row: EntryRow) => row.companyId !== null || row.paidAfterBlocked;

const at = (moment: string | null) => (moment ? Date.parse(moment) : 0);
const sorting: Record<EntryPlace, (a: EntryRow, b: EntryRow) => number> = {
  // who is at the door before who is still to create the password, the first to come first
  deciding: (a, b) => Number(isReady(b)) - Number(isReady(a)) || at(a.entryAt ?? a.createdAt) - at(b.entryAt ?? b.createdAt),
  owing: (a, b) => Number(b.overdue) - Number(a.overdue) || (a.boleto?.dueOn ?? '9').localeCompare(b.boleto?.dueOn ?? '9'),
  settled: (a, b) => at(b.paidAt) - at(a.paidAt),
  closed: (a, b) => at(b.entryAt ?? b.createdAt) - at(a.entryAt ?? a.createdAt),
};

/** The companies of each place, each in the order that helps there. */
export function byPlace(rows: EntryRow[]): Record<EntryPlace, EntryRow[]> {
  const places: Record<EntryPlace, EntryRow[]> = { deciding: [], owing: [], settled: [], closed: [] };
  for (const row of rows) places[placeOf(row)].push(row);
  for (const place of Object.keys(places) as EntryPlace[]) places[place].sort(sorting[place]);
  return places;
}

const dayAt = (moment: string) => dayLabel(brasiliaDateOf(moment));
const wayOf = (row: EntryRow) => (row.method === 'Pix' ? 'Pix' : 'cartão');
const twoDays = 48 * 60 * 60 * 1000;

/** "há 3 h", "ontem" or "em 12/12/2026", this last one as a calendar in Brasília says it. */
export const since = (moment: string, now = Date.now()) => (now - Date.parse(moment) < twoDays ? ago(moment, now) : `em ${dayAt(moment)}`);

/** Beside the entry: since when. */
export function entryHint(row: EntryRow): string {
  if (row.entry === 'Waiting') return row.companyId ? since(row.entryAt ?? row.createdAt) : 'sem a senha criada';
  return row.entryAt ? `em ${dayAt(row.entryAt)}` : '';
}

/** Beside the payment: until when, or since when and by whose word. */
export function paymentHint(row: EntryRow): string {
  if (row.payment === 'Pending') {
    if (!row.boleto) return row.method === 'Boleto' ? 'sem boleto emitido' : `trocou para ${wayOf(row)}`;
    if (row.boleto.over && !row.overdue) return 'boleto cancelado';
    return `${row.overdue ? 'venceu' : 'vence'} em ${dayLabel(row.boleto.dueOn)}`;
  }
  if (!row.paidAt) return '';
  return row.payment === 'Paid' ? `em ${dayAt(row.paidAt)}, ${row.paidByHand ? 'pela operação' : 'pelo Asaas'}` : `pago em ${dayAt(row.paidAt)}`;
}

/** What the two statuses do not say by themselves about this company, if anything. */
export function noteOf(row: EntryRow): { warns: boolean; text: string } | null {
  if (row.paidAfterBlocked) return { warns: true, text: 'Pagou depois de bloqueada. Libere a entrada ou devolva o dinheiro.' };
  if (row.payment === 'Refunded' && row.entry === 'Allowed') return { warns: true, text: 'O dinheiro foi devolvido e a entrada continua liberada.' };
  if (row.payment === 'Pending' && row.entry !== 'Blocked') {
    if (row.boleto?.over) return { warns: true, text: 'Este boleto não vale mais. Quem comprou gera outro na página do pedido.' };
    if (row.overdue && row.boleto?.lastDay) return { warns: false, text: `O mesmo boleto ainda pode ser pago até ${dayLabel(row.boleto.lastDay)}.` };
    if (row.overdue && !row.boleto) return { warns: true, text: `Trocou o boleto pelo ${wayOf(row)} e ainda não pagou.` };
  }
  if (row.companyId === null && row.entry === 'Allowed' && row.payment !== 'Refunded') return { warns: false, text: 'O portal abre assim que a senha for criada.' };
  return null;
}

/** The numbers at the top. What is owed is of who already came in, as in the finance: without a portal there is nothing to charge. */
export function numbersOf(places: Record<EntryPlace, EntryRow[]>) {
  const ready = places.deciding.filter(isReady).length;
  const inside = places.owing.filter(row => row.companyId !== null);
  const sum = (rows: EntryRow[]) => ({ count: rows.length, value: rows.reduce((total, row) => total + row.value, 0) });
  return {
    ready, unready: places.deciding.length - ready, settled: places.settled.length,
    due: sum(inside.filter(row => !row.overdue)), late: sum(inside.filter(row => row.overdue)),
  };
}
