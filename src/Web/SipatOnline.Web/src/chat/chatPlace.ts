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

export interface Heading { title: string; subtitle: string }
