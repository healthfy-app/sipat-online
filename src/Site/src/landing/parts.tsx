import type { LucideIcon } from 'lucide-react';
import type { ReactNode } from 'react';
import { Signature } from '../components/Signature';
import { display, eyebrow as eyebrowClass, lead as leadClass } from '../components/ui';
import { cn } from '../lib/cn';
import { Words, type Phrase } from '../lib/motion';
import { metal, type PlanName } from '../plans';

/** The top of a part of the page: the platform's line with a small label, a heading in one colour, and a line that explains. */
export function Heading({ eyebrow, parts, lead, light = false, center = false, className }:
  { eyebrow: string; parts: Phrase[]; lead?: ReactNode; light?: boolean; center?: boolean; className?: string }) {
  return (
    <div className={cn('flex max-w-[760px] flex-col gap-4', center && 'mx-auto items-center text-center', className)}>
      <p className={cn(eyebrowClass, light ? 'text-[#cfe0d7]' : 'text-ink-soft')}><Signature onDark={light} />{eyebrow}</p>
      <h2 className={cn(display, 'mt-1', light && 'text-white')}><Words parts={parts} /></h2>
      {lead && <p className={cn(leadClass, 'max-w-[640px]', light ? 'text-[#c3d6cb]' : 'text-muted')}>{lead}</p>}
    </div>
  );
}

/** One thing a feature does: a line icon, a short title and, if needed, a line under it. */
export function Point({ icon: Icon, title, children, light = false }: { icon: LucideIcon; title: string; children?: ReactNode; light?: boolean }) {
  return (
    <li className="flex gap-3.5">
      <Icon aria-hidden="true" className={cn('mt-0.5 size-5 shrink-0', light ? 'text-mint-300' : 'text-brand')} />
      <span className="flex flex-col gap-0.5">
        <span className={cn('text-base font-bold', light ? 'text-white' : 'text-ink')}>{title}</span>
        {children && <span className={cn('text-[15px] leading-relaxed', light ? 'text-[#b9cfc4]' : 'text-muted')}>{children}</span>}
      </span>
    </li>
  );
}

/** "Do plano Prata em diante": the plan a feature starts at, with a dot in the metal of that plan. */
export function FromPlan({ plan, light = false }: { plan: PlanName; light?: boolean }) {
  return (
    <span className={cn('inline-flex items-center gap-2 text-sm font-semibold', light ? 'text-[#b9cfc4]' : 'text-muted')}>
      <span aria-hidden="true" className={cn('size-2.5 rounded-full', metal[plan])} />
      <span>{plan === 'Diamante' ? 'No plano ' : 'Do plano '}<strong className={light ? 'text-white' : 'text-ink'}>{plan}</strong>{plan === 'Diamante' ? '' : ' em diante'}</span>
    </span>
  );
}
