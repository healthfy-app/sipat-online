import { Check, Clock3, CircleCheck, MessageCircleMore } from 'lucide-react';
import type { ReactNode } from 'react';
import type { HelpRow, HelpStatus } from '@/api';
import { cn } from '@/lib/utils';
import { Avatar } from '@/profile/Avatar';
import { ago, answeringStatus, askedStatus, late } from './helpText';
import { subjectOf } from './subjects';

/** The mark of the help in the chat: the dark green of the stage with the yellow of the signs, so it is told from a group at a glance. */
export const mark = 'grid shrink-0 place-items-center rounded-full bg-forest text-signal';

const rowClass = 'm-0 flex w-full cursor-pointer items-center gap-3 border-0 border-b border-border bg-card px-4 py-2.5 text-left text-foreground transition-colors hover:bg-accent/60 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring';

const statusLook: Record<HelpStatus, { icon: typeof Clock3; look: string }> = {
  waiting: { icon: Clock3, look: 'bg-warning-soft text-warning' },
  answered: { icon: MessageCircleMore, look: 'bg-success-soft text-success' },
  closed: { icon: CircleCheck, look: 'bg-muted text-muted-foreground' },
};

/** Whose turn it is, in words and never by color alone. */
export function StatusPill({ status, asking, className }: { status: HelpStatus; asking: boolean; className?: string }) {
  const { icon: Icon, look } = statusLook[status];
  return (
    <span className={cn('inline-flex w-fit shrink-0 items-center gap-1 rounded-full px-2 py-0.5 text-xs leading-normal font-semibold whitespace-nowrap', look, className)}>
      <Icon aria-hidden="true" className="size-3" />{(asking ? askedStatus : answeringStatus)[status]}
    </span>
  );
}

/** A request in the list of who asked: what it was, and how it is going. */
export function AskedRow({ row, onOpen }: { row: HelpRow; onOpen: () => void }) {
  const Icon = subjectOf(row.subject).icon;
  return (
    <button className={cn(rowClass, 'min-h-16', row.unread && 'bg-accent/50')} onClick={onOpen} type="button">
      <span aria-hidden="true" className={cn('grid size-10 shrink-0 place-items-center rounded-full', row.status === 'closed' ? 'bg-muted text-muted-foreground' : 'bg-accent text-accent-foreground')}><Icon className="size-5" /></span>
      <span className="grid min-w-0 flex-1 gap-1">
        <strong className={cn('truncate text-[0.9375rem]', row.unread ? 'font-bold' : 'font-semibold', row.status === 'closed' && 'font-medium text-muted-foreground')} data-no-translate>{row.excerpt}</strong>
        <span className="flex items-center justify-between gap-2">
          <StatusPill asking status={row.status} />
          <span className="shrink-0 text-xs text-muted-foreground">{ago(row.lastMessageAt)}</span>
        </span>
      </span>
      {row.unread && <span className="size-2.5 shrink-0 rounded-full bg-sipat"><span className="sr-only">Resposta nova</span></span>}
    </button>
  );
}

/** A request in the queue of who answers: who asked, what, and for how long they wait. */
export function QueueRow({ row, current = false, status = false, onOpen }: {
  row: HelpRow;
  current?: boolean;
  /** Says how it is going: in a list with all of them together. */
  status?: boolean;
  onOpen: () => void;
}) {
  const place = [row.company, row.unit].filter(Boolean).join(' · ');
  const waiting = row.status === 'waiting' && row.waitingSince;
  return (
    <button aria-current={current || undefined} className={cn(rowClass, 'items-start py-3', current && 'bg-accent hover:bg-accent')} onClick={onOpen} type="button">
      <Avatar name={row.requester} picture={row.picture} />
      <span className="grid min-w-0 flex-1 gap-0.5">
        <span className="flex items-baseline justify-between gap-2">
          <strong className="truncate text-[0.9375rem] font-semibold" data-no-translate="name">{row.requester}</strong>
          <span className={cn('shrink-0 text-xs', waiting && late(row.waitingSince) ? 'font-bold text-warning' : 'text-muted-foreground')}>{ago(waiting || row.lastMessageAt)}</span>
        </span>
        <span className="line-clamp-2 text-sm leading-snug wrap-anywhere text-foreground/85" data-no-translate>{row.excerpt}</span>
        <span className="truncate text-xs text-muted-foreground">{subjectOf(row.subject).name}{place && <> · <span data-no-translate>{place}</span></>}</span>
        {status && <StatusPill asking className="mt-1" status={row.status} />}
      </span>
    </button>
  );
}

export function Empty({ children }: { children: ReactNode }) {
  return <p className="m-auto max-w-64 px-4 py-10 text-center text-sm leading-relaxed text-muted-foreground">{children}</p>;
}

export function Failure({ children, onRetry }: { children: ReactNode; onRetry: () => void }) {
  return (
    <div className="m-auto grid max-w-64 justify-items-center gap-3 px-4 py-10 text-center" role="alert">
      <p className="m-0 text-sm text-destructive">{children}</p>
      <button className="m-0 min-h-10 cursor-pointer rounded-lg border border-border bg-card px-4 text-sm font-semibold text-foreground transition-colors hover:bg-accent focus-visible:outline-2 focus-visible:outline-ring" onClick={onRetry} type="button">Tentar de novo</button>
    </div>
  );
}

/** A small act over the conversation. */
export function StripButton({ icon: Icon = Check, children, disabled, onClick }: { icon?: typeof Clock3; children: ReactNode; disabled?: boolean; onClick: () => void }) {
  return (
    <button className="m-0 inline-flex min-h-8 cursor-pointer items-center gap-1.5 rounded-lg border border-border bg-card px-2.5 text-[0.8125rem] leading-none font-semibold text-foreground transition-[background-color,border-color,transform] duration-150 hover:border-accent-foreground/25 hover:bg-accent active:not-disabled:scale-[0.97] disabled:cursor-default disabled:opacity-50 focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-ring"
      disabled={disabled} onClick={onClick} type="button">
      <Icon aria-hidden="true" className="size-3.5 shrink-0" />{children}
    </button>
  );
}
