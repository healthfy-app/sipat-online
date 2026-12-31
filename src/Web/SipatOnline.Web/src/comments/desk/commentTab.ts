import type { CommentView } from '@/api';

export type CommentTab = CommentView | 'muted';

/** How each tab of the page of comments is written in its address; it opens on all of them. */
const names: Record<CommentTab, string | null> = { all: null, questions: 'perguntas', reported: 'denunciados', removed: 'removidos', muted: 'silenciados' };

/** The tab an address asks for. */
export const commentTabOf = (name: string | null): CommentTab =>
  (Object.keys(names) as CommentTab[]).find(tab => name !== null && names[tab] === name) ?? 'all';

/** The address, inside a company, of its comments on a tab. */
export const commentTabPage = (tab: CommentTab) => (names[tab] ? `comentarios?aba=${names[tab]}` : 'comentarios');

/** The address of the page with another tab open. */
export function withCommentTab(params: URLSearchParams, tab: CommentTab): URLSearchParams {
  const next = new URLSearchParams(params);
  if (names[tab]) next.set('aba', names[tab]); else next.delete('aba');
  return next;
}
