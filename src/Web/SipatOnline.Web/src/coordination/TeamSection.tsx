import type { ReactNode } from 'react';

export const teamList = 'm-0 grid list-none overflow-hidden rounded-lg bg-card p-0 shadow-card [&>li+li]:border-t [&>li+li]:border-border';

/** One of the parts of the administration. */
export const TeamSection = ({ title, hint, children }: { title: string; hint: string; children: ReactNode }) => <section aria-label={title} className="grid gap-2">
  <h2 className="m-0 flex flex-wrap items-baseline gap-x-2 text-[0.6875rem] font-semibold uppercase tracking-[0.08em] text-muted-foreground">
    {title}<span className="font-medium normal-case tracking-normal">{hint}</span>
  </h2>
  {children}
</section>;
