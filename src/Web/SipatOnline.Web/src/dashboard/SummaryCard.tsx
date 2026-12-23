import type { LucideIcon } from 'lucide-react';
import { cn } from '@/lib/utils';

export default function SummaryCard({ icon: Icon, label, value, note, tone, pressed, onClick }: {
  icon: LucideIcon; label: string; value: string; note?: string;
  /** warning: something to act on; with `onClick`, the card shows who it is in the list below. */
  tone?: 'warning'; pressed?: boolean; onClick?: () => void;
}) {
  const body = (
    <>
      <span className="flex items-center justify-between gap-3">
        <span className={cn('text-[0.8125rem] font-medium', tone === 'warning' ? 'text-warning' : 'text-muted-foreground')}>{label}</span>
        <span aria-hidden="true" className={cn('grid size-8 place-items-center rounded-full', tone === 'warning' ? 'bg-card text-warning' : 'bg-muted text-foreground')}><Icon className="size-4" /></span>
      </span>
      <strong className="text-3xl font-semibold tracking-tight tabular-nums">{value}</strong>
      {note && <small className="text-xs text-muted-foreground">{note}</small>}
      {onClick && <span className="text-xs font-semibold text-warning underline-offset-2 group-hover:underline">{pressed ? 'Mostrando na lista' : 'Ver quem são'}</span>}
    </>
  );
  const card = cn('grid min-w-0 content-start gap-2 rounded-xl px-5 py-4 shadow-card max-sm:px-4', tone === 'warning' ? 'bg-warning-soft' : 'bg-card');
  if (!onClick) return <article className={card}>{body}</article>;
  return (
    <button aria-pressed={pressed} className={cn(card, 'group m-0 w-full cursor-pointer border-0 text-left font-[inherit] text-foreground hover:ring-2 hover:ring-warning/30 aria-pressed:ring-2 aria-pressed:ring-warning/60')}
      onClick={onClick} type="button">
      {body}
    </button>
  );
}
