import type { LucideIcon } from 'lucide-react';
import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

/** The card of the pages of a forgotten password: one thing to do, in the middle of the screen, as large as a phone. */
export function RecoveryCard({ icon: Icon, tone = 'plain', title, titleId, children }: {
  icon: LucideIcon; tone?: 'plain' | 'done'; title: string; titleId: string; children: ReactNode;
}) {
  return <main className="grid min-h-dvh place-items-center bg-background px-4 py-10" id="app-content" tabIndex={-1}>
    <section aria-labelledby={titleId} className="grid w-[min(26rem,100%)] gap-5 rounded-2xl border border-border bg-card px-6 py-8 shadow-card motion-safe:animate-arrive max-sm:px-4">
      <div className="grid justify-items-center gap-3 text-center">
        <span aria-hidden="true" className={cn('grid size-12 place-items-center rounded-full', tone === 'done' ? 'bg-success-soft text-success' : 'bg-primary/10 text-primary')}>
          <Icon className="size-5" />
        </span>
        <h1 className="m-0 text-xl leading-snug font-semibold tracking-tight text-balance" id={titleId}>{title}</h1>
      </div>
      {children}
    </section>
  </main>;
}
