import type { ReactNode } from 'react';
import type { ChatGroup } from '@/api';

/** Where one is inside the chat: each place that opens goes over the one before, and "voltar" takes it out. */
export type Place =
  | { at: 'list' }
  | { at: 'group'; group: ChatGroup }
  | { at: 'moderation' }
  | { at: 'ask' }
  | { at: 'support' }
  | { at: 'desk' }
  | { at: 'new'; channel: 'ask' | 'support'; subject: string; start?: string; originId?: number }
  | { at: 'request'; channel: 'ask' | 'support' | 'desk'; id: number; draft?: string };

/** What the header says; the name of somebody or of a group comes marked, so the language of the page leaves it alone. */
export interface Heading { title: ReactNode; subtitle: ReactNode }
