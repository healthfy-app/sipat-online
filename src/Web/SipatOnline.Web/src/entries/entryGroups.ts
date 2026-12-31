import type { EntryFigure, EntryGroup } from '@/api';
import type { EntryPlace } from './entryStatus';

export const tabs = { pendentes: 'Pendentes', 'em-dia': 'Em dia', encerradas: 'Encerradas' } as const;
export type Tab = keyof typeof tabs;
export const isTab = (value: string | null): value is Tab => value !== null && value in tabs;
export const groupOf: Record<Tab, EntryGroup> = { pendentes: 'Pending', 'em-dia': 'Settled', encerradas: 'Closed' };
export const tabOf: Record<EntryPlace, Tab> = { deciding: 'pendentes', owing: 'pendentes', settled: 'em-dia', closed: 'encerradas' };

/** The numbers of the top that list a part of the pending ones, as the address says them. */
export const alone = {
  esperando: { figure: 'Ready', title: 'Esperando você' },
  'a-receber': { figure: 'Due', title: 'A receber' },
  'em-atraso': { figure: 'Late', title: 'Em atraso' },
} as const satisfies Record<string, { figure: EntryFigure; title: string }>;
export type Alone = keyof typeof alone;
