import { ArrowUpRight, Lock } from 'lucide-react';
import type { ReactNode } from 'react';
import type { CompanyPlan } from '@/api';
import { planInfo } from './planCatalog';
import { cn } from '@/lib/utils';
import { metal, metalButton } from './metal';
import { onUpgrade } from './buyPlan';
import { availableIn, type PlanLock, planOf, upgradeLink } from './offers';
import { usePlan } from './PlanContext';

/** The small lock beside what the plan holds back: whoever draws it says what it is, and the plan that has it comes along. */
export function LockTag({ lock, ...tag }: { lock: PlanLock; compact?: boolean; className?: string }) {
  return <PlanTag plan={planOf(lock)} {...tag} />;
}

/** The same lock, of a plan (in the menu, on a button), in the metal of that plan. */
export function PlanTag({ plan, compact = false, className }: { plan: CompanyPlan; /** Only the lock: the menu has no room for the name. */ compact?: boolean; className?: string }) {
  const info = planInfo(plan);
  return <span className={cn('inline-flex h-5 shrink-0 items-center justify-center gap-1 rounded-full text-[0.6875rem] leading-none font-bold shadow-[inset_0_0_0_1px_rgb(255_255_255/55%),0_1px_2px_rgb(0_0_0/14%)]', compact ? 'w-5' : 'px-1.5', metal[plan], className)}
    title={`Disponível ${availableIn(plan)}`}>
    {/* a menu paints its icons; the lock keeps the color of its metal */}
    <Lock aria-hidden="true" className="size-[0.6875rem]! text-inherit!" strokeWidth={2.6} />
    {!compact && <span aria-hidden="true">{info.label}</span>}
    <span className="sr-only">, disponível {availableIn(plan)}</span>
  </span>;
}

/** The lock at the corner of an icon button: the action is there, and opens the upgrade. The button is `relative`. */
export function LockDot({ lock, className }: { lock: PlanLock; className?: string }) {
  return <span aria-hidden="true" className={cn('absolute right-0.5 bottom-0.5 grid size-3.5 place-items-center rounded-full shadow-[inset_0_0_0_1px_rgb(255_255_255/60%),0_1px_2px_rgb(0_0_0/25%)]', metal[planOf(lock)], className)}>
    <Lock className="size-2!" strokeWidth={3.2} />
  </span>;
}

/** The line the person reads first: what they opened is of a plan above theirs. On the dark green stage. */
export function AvailableIn({ plan, className }: { plan: CompanyPlan; className?: string }) {
  return <p className={cn('m-0 inline-flex w-fit items-center gap-1.5 rounded-full px-3 py-1 text-[0.8125rem] leading-tight font-bold max-sm:text-xs', metal[plan], className)}>
    <Lock aria-hidden="true" className="size-3.5 shrink-0" strokeWidth={2.6} />
    Este conteúdo está disponível {availableIn(plan)}
  </p>;
}

/** The medal of a plan, large, as it stands on the stage. */
export function PlanMedallion({ plan, className }: { plan: CompanyPlan; className?: string }) {
  const info = planInfo(plan);
  const Icon = info.icon;
  return <span aria-hidden="true" className={cn('relative grid size-14 shrink-0 place-items-center rounded-2xl shadow-[0_14px_30px_-12px_rgb(0_0_0/65%),inset_0_0_0_1px_rgb(255_255_255/55%)]', metal[plan], className)}>
    <Icon className="size-7" />
  </span>;
}

/**
 * The way to buy it: the sales conversation, in another tab; a partner's manager goes to the site's checkout instead. The
 * button is made of the plan's metal. Who does not choose the plan (a coordinator) reads who does.
 */
export function UpgradeButton({ plan, companyName, children, className }: { plan: CompanyPlan; companyName?: string; children?: ReactNode; className?: string }) {
  const { buys } = usePlan();
  if (!buys) return <p className="m-0 text-[0.8125rem] leading-snug opacity-85">Quem muda o plano é o administrador da sua empresa.</p>;
  return <a className={cn(
    'group/upgrade relative inline-flex min-h-11 items-center justify-center gap-2 overflow-hidden rounded-xl px-5 text-[0.9375rem] leading-tight font-bold no-underline',
    'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal', metalButton[plan], className)}
    data-autofocus href={upgradeLink(plan, companyName)} onClick={onUpgrade(plan)} rel="noreferrer" target="_blank">
    <span className="relative z-10">{children ?? `Quero o plano ${plan}`}</span>
    <ArrowUpRight aria-hidden="true" className="relative z-10 size-4 shrink-0 transition-transform duration-200 group-hover/upgrade:translate-x-0.5 group-hover/upgrade:-translate-y-0.5" strokeWidth={2.4} />
    <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent via-white/55 to-transparent motion-safe:block motion-safe:animate-shine" />
  </a>;
}
