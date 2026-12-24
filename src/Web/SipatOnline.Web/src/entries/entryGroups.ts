import type { EntryGroup } from '@/api';
import type { EntryPlace } from './entryStatus';

export const tabs = { pendentes: 'Pendentes', 'em-dia': 'Em dia', encerradas: 'Encerradas' } as const;
export type Tab = keyof typeof tabs;
export const isTab = (value: string | null): value is Tab => value !== null && value in tabs;
export const groupOf: Record<Tab, EntryGroup> = { pendentes: 'Pending', 'em-dia': 'Settled', encerradas: 'Closed' };
export const tabOf: Record<EntryPlace, Tab> = { deciding: 'pendentes', owing: 'pendentes', settled: 'em-dia', closed: 'encerradas' };
