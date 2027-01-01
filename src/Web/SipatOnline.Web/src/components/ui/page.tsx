import type { ComponentProps, ReactNode } from 'react';
import { classicButton } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { pageArrival } from '@/ui/motion';

/** Cabeçalho padrão das telas: título, descrição e ações à direita. */
export function PageHeader({
  title,
  description,
  eyebrow,
  badge,
  actions,
  className,
}: {
  title: ReactNode;
  description?: ReactNode;
  eyebrow?: ReactNode;
  badge?: ReactNode;
  actions?: ReactNode;
  className?: string;
}) {
  return (
    <header className={cn('flex flex-wrap items-end justify-between gap-4', className)} data-slot="page-header">
      <div className="grid min-w-0 gap-1">
        {eyebrow && <p className="m-0 text-[0.6875rem] font-bold uppercase tracking-[0.08em] text-primary">{eyebrow}</p>}
        <div className="flex flex-wrap items-center gap-2.5">
          <h1 className="m-0 text-[clamp(1.5rem,2.6vw,1.875rem)] font-semibold leading-tight tracking-[-0.025em]">{title}</h1>
          {badge}
        </div>
        {description && <p className="m-0 text-sm text-muted-foreground">{description}</p>}
      </div>
      {actions && <div className="flex flex-wrap gap-2 max-sm:w-full max-sm:[&>*]:flex-1">{actions}</div>}
    </header>
  );
}

/** The frame of a management screen: centred, at most 1600px wide, fading in as it arrives. */
export function PageContent({ className, ...props }: ComponentProps<'div'>) {
  return <div className={cn('mx-auto grid w-[min(100%,1600px)] max-w-[1600px] gap-[24px] [align-content:start] motion-safe:animate-surface-arrive', className)} {...props} />;
}

/** A screen that has nothing to show says why, and offers the way back when there is one. */
export function DeadEnd({ message, back, onBack }: { message: ReactNode; back?: string; onBack?: () => void }) {
  return (
    <div className="grid justify-items-center rounded-[0.625rem] border border-border bg-card px-[1.375rem] py-[3.125rem] text-center">
      <p className="mb-[1.0625rem] max-w-[23.75rem] text-[0.83rem] leading-[1.55] text-muted-foreground">{message}</p>
      {back && <button className={classicButton()} onClick={onBack} type="button">{back}</button>}
    </div>
  );
}

/** What was just done. Over a full-screen editor it floats at the foot of the window instead of taking a line. */
export function SuccessMessage({ floating, children }: { floating?: boolean; children: ReactNode }) {
  return (
    <p className={cn(
      'mx-0 mt-0 mb-[1.125rem] rounded-[0.5625rem] border border-accent-line bg-accent px-[0.9375rem] py-3 text-[0.85rem] text-primary-strong motion-safe:animate-feedback-arrive',
      floating && 'fixed bottom-5 left-1/2 z-30 m-0 max-w-[min(32rem,calc(100%-2rem))] rounded-[0.5rem] border-0 bg-foreground px-4 py-2.5 text-[0.875rem] text-white shadow-[0_12px_28px_-12px_--alpha(var(--color-ink)/50%)] [transform:translateX(-50%)]',
    )} role="status">{children}</p>
  );
}

/** Página com largura e espaçamento padrão; os blocos chegam um depois do outro. */
export function Page({ className, children, ...props }: ComponentProps<'div'> & { children: ReactNode }) {
  return <div className={cn('grid min-w-0 grid-cols-[minmax(0,1fr)] gap-5 text-foreground', pageArrival, className)} {...props}>{children}</div>;
}

/** Estado vazio com mensagem e ação opcional. */
export function EmptyState({ title, description, action, className }: {
  title: ReactNode;
  description?: ReactNode;
  action?: ReactNode;
  className?: string;
}) {
  return (
    <div className={cn('grid justify-items-center gap-3 rounded-lg border border-dashed border-border px-4 py-12 text-center', className)}>
      <h3 className="m-0 text-base font-semibold text-foreground">{title}</h3>
      {description && <p className="m-0 max-w-md text-sm text-muted-foreground">{description}</p>}
      {action}
    </div>
  );
}

/**
 * Indicador numérico de resumo (ex.: total de participantes). With `onClick` it shows what it counts: beside the page or,
 * when the page has that list already, in it, and then `pressed` says whether the list is showing only them.
 */
export function Stat({ label, value, hint, onClick, pressed, className }: {
  label: ReactNode; value: ReactNode; hint?: ReactNode; onClick?: () => void; pressed?: boolean; className?: string;
}) {
  const frame = cn('grid gap-1 rounded-lg bg-card px-5 py-4 shadow-card', className);
  const body = <>
    <span className="text-[0.8125rem] font-medium text-muted-foreground">{label}</span>
    <strong className={cn('text-2xl font-semibold tabular-nums tracking-tight', onClick && 'text-primary')}>{value}</strong>
    {hint && <span className="text-xs text-muted-foreground">{hint}</span>}
  </>;
  if (!onClick) return <div className={frame}>{body}</div>;
  return (
    <button aria-pressed={pressed} className={cn(frame, 'm-0 w-full cursor-pointer border-0 text-left text-foreground [font:inherit] hover:ring-2 hover:ring-primary/20 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
      pressed && 'ring-2 ring-primary/50 hover:ring-primary/50')} onClick={onClick} type="button">{body}</button>
  );
}
