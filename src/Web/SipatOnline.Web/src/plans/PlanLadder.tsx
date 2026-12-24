import { ArrowUpRight, Check } from 'lucide-react';
import { planOptions, planRank } from './planCatalog';
import { planFeatures } from './planFeatures';
import { cn } from '@/lib/utils';
import { metalButton } from './metal';
import { onUpgrade } from './buyPlan';
import { upgradeLink } from './offers';
import { usePlan } from './PlanContext';

/** The four plans side by side: what each one adds, the one the company has, and the way up to the others. */
export default function PlanLadder() {
  const { capabilities, companyName } = usePlan();
  const current = capabilities?.plan ?? null;
  const at = current ? planRank(current) : -1;
  return <section aria-label="Os planos" className="grid gap-3">
    <h2 className="m-0 text-lg font-semibold tracking-tight">O que cada plano tem</h2>
    <ul className="m-0 grid list-none gap-4 p-0 sm:grid-cols-2 xl:grid-cols-4">
      {planOptions.map((plan, index) => {
        const Icon = plan.icon;
        const mine = index === at;
        const above = at >= 0 && index > at;
        return <li className={cn('flex flex-col gap-4 rounded-2xl border bg-card p-5', mine ? 'border-primary shadow-card ring-1 ring-primary' : 'border-border')} key={plan.id}>
          <div className="flex items-center gap-3">
            <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-xl" style={{ backgroundColor: plan.tint, color: plan.ink }}><Icon className="size-6" /></span>
            <strong className="text-lg leading-tight font-semibold tracking-tight">{plan.label}</strong>
            {mine && <span className="ml-auto rounded-full bg-primary px-2.5 py-1 text-xs leading-none font-semibold text-primary-foreground">Seu plano</span>}
          </div>
          <ul className="m-0 grid flex-1 list-none content-start gap-2 p-0">
            {index > 0 && <li className="text-sm font-semibold text-muted-foreground">Tudo do {planOptions[index - 1].label} e mais:</li>}
            {planFeatures.filter(feature => feature.from === plan.id).map(feature => <li className="flex items-start gap-2 text-sm leading-snug" key={feature.label}>
              <Check aria-hidden="true" className="mt-px size-4 shrink-0 text-success" strokeWidth={2.5} />{feature.label}
            </li>)}
          </ul>
          {above && <a className={cn('inline-flex min-h-11 items-center justify-center gap-1.5 rounded-xl px-4 text-sm font-bold no-underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring', metalButton[plan.id])}
            href={upgradeLink(plan.id, companyName)} onClick={onUpgrade(plan.id)} rel="noreferrer" target="_blank">Quero o {plan.label} <ArrowUpRight aria-hidden="true" className="size-4" /></a>}
        </li>;
      })}
    </ul>
  </section>;
}
