import { Send } from 'lucide-react';
import type { FormEvent, ReactNode } from 'react';
import { brasiliaToday } from '@/access/dates';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';

// what the groups of the chat and its help share: how a message looks, the day between two of them, and where one writes

export const sayError = (error: unknown): string => (error instanceof TypeError ? 'Sem conexão com o servidor. Confira a internet e tente de novo.'
  : error instanceof Error ? error.message : 'Não foi possível concluir. Tente de novo.');
// hours and days are said in Brasília, where the companies are, whatever the zone of the browser
const hour = new Intl.DateTimeFormat('pt-BR', { hour: '2-digit', minute: '2-digit', timeZone: 'America/Sao_Paulo' });
const day = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', day: '2-digit', month: 'long', timeZone: 'America/Sao_Paulo' });
export const sameDay = (a: string, b: string): boolean => brasiliaToday(new Date(a)) === brasiliaToday(new Date(b));

/** The ground the messages stand on. */
export const ground = 'flex flex-1 flex-col gap-1 overflow-y-auto bg-[#e4eae7] px-3 py-3 [scrollbar-width:thin]';

export function DayMark({ at }: { at: string }) {
  return <p className="mx-auto my-2 rounded-full border border-[#cfd8d4] bg-white px-3 py-1 text-xs font-semibold text-[#2f423c] shadow-card first-letter:uppercase">{day.format(new Date(at))}</p>;
}

/** A message: mine on the right, in the green of the chat; the others' on the left, with who wrote the first of a run. */
export function Bubble({ mine, operation, author, picture, first, body, sentAt, removed = false, by, children }: {
  mine: boolean; operation: boolean; author: string; picture: string | null; first: boolean; body: string | null; sentAt: string; removed?: boolean;
  /** On my side but written by someone else of it: who. */
  by?: string | null;
  children?: ReactNode;
}) {
  return (
    <div className={cn('group flex max-w-full items-end gap-2', mine && 'flex-row-reverse', first ? 'mt-2' : 'mt-0')}>
      {!mine && (first ? <Avatar name={author} operation={operation} picture={picture} /> : <span className="w-9 shrink-0" />)}
      <div className={cn('grid max-w-[78%] gap-0.5 rounded-2xl px-3 py-2 text-[0.9375rem] leading-snug shadow-card',
        mine ? 'rounded-br-md bg-[#14694b] text-white' : 'rounded-bl-md border border-[#cfd8d4] bg-white text-[#12241f]',
        operation && !mine && 'bg-[#12332c] text-white', removed && 'opacity-70')}>
        {first && !mine && <strong className={cn('text-xs font-semibold', operation ? 'text-signal' : 'text-primary')}>{author}</strong>}
        {first && mine && by && <strong className="text-xs font-semibold text-white/85">{by}</strong>}
        {removed && <em className="text-[0.8125rem] not-italic opacity-80">Mensagem removida</em>}
        {body !== null && <span className={cn('wrap-anywhere whitespace-pre-wrap', removed && 'line-through')}>{body}</span>}
        <span className={cn('justify-self-end text-xs font-medium', mine || operation ? 'text-white/85' : 'text-[#4a5c56]')}>{hour.format(new Date(sentAt))}</span>
      </div>
      {children}
    </div>
  );
}

/** Where one writes: Enter sends, Shift+Enter breaks the line. */
export function Composer({ id, label, placeholder, maximum, text, sending, autoFocus, onText, onSend }: {
  id: string; label: string; placeholder: string; maximum: number; text: string; sending: boolean; autoFocus?: boolean; onText: (text: string) => void; onSend: () => void;
}) {
  return (
    <form className="flex items-end gap-2 border-t border-border bg-card p-2.5" onSubmit={(event: FormEvent) => { event.preventDefault(); if (text.trim() && !sending) onSend(); }}>
      <label className="sr-only" htmlFor={id}>{label}</label>
      <textarea autoFocus={autoFocus} className="field-sizing-content max-h-28 min-h-11 flex-1 resize-none rounded-2xl [scrollbar-width:thin] border border-input bg-card px-3.5 py-2.5 font-sans text-[0.9375rem] leading-snug text-foreground outline-none placeholder:text-muted-foreground focus:border-primary focus:shadow-[0_0_0_3px_color-mix(in_srgb,var(--color-primary)_15%,transparent)]"
        id={id} maxLength={maximum} onChange={event => onText(event.target.value)}
        onKeyDown={event => { if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) { event.preventDefault(); event.currentTarget.form?.requestSubmit(); } }}
        placeholder={placeholder} rows={1} value={text} />
      <button aria-label="Enviar" className="grid size-11 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-[#14694b] p-0 text-white transition-[transform,background-color,opacity] hover:bg-[#0f5a40] active:scale-95 disabled:cursor-default disabled:bg-[#5d7c71] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#14694b]"
        disabled={sending || text.trim().length === 0} type="submit">
        <Send aria-hidden="true" className="size-5" />
      </button>
    </form>
  );
}
