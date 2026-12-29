import type { LucideIcon } from 'lucide-react';
import type { ReactNode } from 'react';
import { display, eyebrow as eyebrowClass, eyebrowLight, lead as leadClass, leadLight } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal, Words, type Phrase } from '../lib/motion';
import { metal, planWith, topPlan } from '../plans';

/** The top of a part of the page: a small label, a heading whose words rise into place, and a line that explains. */
export function Heading({ eyebrow, parts, lead, light = false, center = false, className }:
  { eyebrow: string; parts: Phrase[]; lead?: ReactNode; light?: boolean; center?: boolean; className?: string }) {
  return (
    <div className={cn('flex max-w-[820px] flex-col gap-4', center && 'mx-auto items-center text-center', className)}>
      <Reveal as="p" className={light ? eyebrowLight : eyebrowClass}>{eyebrow}</Reveal>
      <h2 className={cn(display, light && 'text-white')}>
        <Words parts={parts} accentClassName={light ? 'text-signal' : 'text-brand'} />
      </h2>
      {lead && <Reveal as="p" delay={140} className={cn(light ? leadLight : leadClass, 'max-w-[680px]')}>{lead}</Reveal>}
    </div>
  );
}

/** One thing a feature does: an icon on a soft tile, a short title and, if needed, a line under it. */
export function Point({ icon: Icon, title, children, light = false }: { icon: LucideIcon; title: string; children?: ReactNode; light?: boolean }) {
  return (
    <li className="flex gap-3.5">
      <span className={cn('grid size-10 shrink-0 place-items-center rounded-xl', light ? 'bg-white/10 text-mint-300' : 'bg-mint-100 text-brand')}>
        <Icon aria-hidden="true" className="size-5" />
      </span>
      <span className="flex flex-col gap-0.5 pt-0.5">
        <span className={cn('text-base font-bold', light ? 'text-white' : 'text-ink')}>{title}</span>
        {children && <span className={cn('text-[15px] leading-relaxed', light ? 'text-moss-165' : 'text-muted')}>{children}</span>}
      </span>
    </li>
  );
}

/** "Do plano Prata em diante": the plan a feature starts at, in the metal of that plan. */
export function FromPlan({ having, light = false }: { having: keyof typeof planWith; light?: boolean }) {
  const plan = planWith[having], alone = plan === topPlan;
  return (
    <span className={cn('inline-flex items-center gap-2 text-sm font-semibold', light ? 'text-moss-165' : 'text-muted')}>
      {alone ? 'No plano' : 'Do plano'}
      <span className={cn('rounded-full px-3 py-1 text-[13px] font-extrabold', metal[plan])}>{plan}</span>
      {alone ? '' : 'em diante'}
    </span>
  );
}

/** The title of a large card inside a part of the page. */
export const cardTitle = 'font-display text-[clamp(1.75rem,3vw,2.125rem)] font-extrabold leading-[1.08] tracking-[-0.02em] text-balance';
