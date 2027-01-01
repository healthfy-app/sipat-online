import type { LucideIcon } from 'lucide-react';
import { cn } from '@/lib/utils';

/** A number of people on top of the overview. With `onClick` the card opens who they are; `warning` is something to act on. */
export default function SummaryCard({ icon: Icon, label, value, note, tone, onClick }: {
  icon: LucideIcon; label: string; value: string; note?: string; tone?: 'warning'; onClick?: () => void;
}) {
  const body = (
    <>
      <span className="flex items-center justify-between gap-3">
        <span className={cn('text-[0.8125rem] font-medium', tone === 'warning' ? 'text-warning' : 'text-muted-foreground')}>{label}</span>
        <span aria-hidden="true" className={cn('grid size-8 place-items-center rounded-full', tone === 'warning' ? 'bg-card text-warning' : 'bg-muted text-foreground')}><Icon className="size-4" /></span>
      </span>
      <strong className="text-3xl font-semibold tracking-tight tabular-nums">{value}</strong>
      {note && <small className="text-xs text-muted-foreground">{note}</small>}
      {onClick && <span className={cn('text-xs font-semibold underline-offset-2 group-hover:underline', tone === 'warning' ? 'text-warning' : 'text-primary')}>Ver quem são</span>}
    </>
  );
  const card = cn('grid min-w-0 content-start gap-2 rounded-xl px-5 py-4 shadow-card max-sm:px-4', tone === 'warning' ? 'bg-warning-soft' : 'bg-card');
  if (!onClick) return <article className={card}>{body}</article>;
  return (
    <button className={cn(card, 'group m-0 w-full cursor-pointer border-0 text-left font-[inherit] text-foreground hover:ring-2 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring', tone === 'warning' ? 'hover:ring-warning/30' : 'hover:ring-primary/20')}
      onClick={onClick} type="button">
      {body}
    </button>
  );
}
