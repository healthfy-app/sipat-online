import { Building2, CircleDollarSign, Coins, Hourglass, Receipt, Target, TrendingDown, TrendingUp, Users, type LucideIcon } from 'lucide-react';
import type { ReactNode } from 'react';
import type { FinanceReport } from '@/api';
import { CountUp } from '@/components/ui/count-up';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';
import { centsAsMoney, money, perPerson, type Scenario } from './format';
import { plural } from '@/lib/format';

const cents = (value: number) => Math.round(value * 100);

/** The year on the dark green of the platform: what came in (and how it moved), what is due, what to expect, and from whom. */
export function FinanceHero({ report, scenario }: { report: FinanceReport; scenario: Scenario }) {
  const { totals, year } = report;
  const sold = totals.received + totals.toReceive;
  const renewals = totals.renewal[scenario];
  // with nothing the year before, or nothing yet in this one, a percentage would mean nothing
  const change = totals.previousReceived > 0 && totals.received > 0 ? Math.round((totals.received - totals.previousReceived) / totals.previousReceived * 100) : null;
  const active = report.companies.filter(company => company.id && company.isActive).length;
  const each = perPerson(sold, totals.people);

  return <section aria-label={`Números de ${year}`}
    className="relative grid items-center gap-6 overflow-hidden rounded-2xl bg-[radial-gradient(120%_120%_at_0%_0%,var(--color-fern-626)_0%,var(--color-forest-deep)_62%)] p-6 text-white shadow-[0_24px_48px_-28px_--alpha(var(--color-forest-deep)/70%)] md:p-8 xl:grid-cols-[auto_minmax(0,1fr)]">
    <div className="flex items-center gap-5">
      <span aria-hidden="true" className="relative grid size-16 shrink-0 place-items-center rounded-full bg-white/8 ring-1 ring-white/12 ring-inset">
        <CircleDollarSign className="size-8 text-signal" />
        <Sparkle className="absolute -top-1 -right-1 size-3.5 text-signal opacity-0 motion-safe:animate-twinkle" />
        <Sparkle className="absolute -bottom-0.5 -left-1.5 size-2.5 text-white opacity-0 motion-safe:animate-twinkle motion-safe:[animation-delay:900ms]" />
      </span>
      <div className="grid gap-1">
        <strong className="text-[clamp(2rem,4.4vw,2.75rem)] leading-none font-semibold tracking-tight whitespace-nowrap tabular-nums">
          <CountUp format={centsAsMoney} value={cents(totals.received)} />
        </strong>
        <span className="text-[0.9375rem] text-white/70">{totals.received === 1 ? 'recebido' : 'recebidos'} em {year}</span>
        {change !== null && <span className={cn('inline-flex w-max items-center gap-1 rounded-full px-2 py-0.5 text-xs font-semibold tabular-nums',
          change > 0 ? 'bg-mint/15 text-mint' : change < 0 ? 'bg-coral-225/15 text-coral-158' : 'bg-white/10 text-white/70')}>
          {change > 0 ? <TrendingUp aria-hidden="true" className="size-3.5" /> : change < 0 ? <TrendingDown aria-hidden="true" className="size-3.5" /> : null}
          {change > 0 ? '+' : ''}{change}% frente a {year - 1}
        </span>}
      </div>
    </div>
    <dl className="m-0 grid grid-cols-2 gap-3 sm:grid-cols-3">
      <HeroFigure icon={Hourglass} label="A receber" note={totals.overdue > 0 ? `${money(totals.overdue)} em atraso` : 'nada em atraso'}>
        <CountUp delay={0.15} format={centsAsMoney} value={cents(totals.toReceive)} />
      </HeroFigure>
      <HeroFigure icon={Target} label={`Previsto para ${year}`} note={renewals > 0 ? `com ${money(renewals)} de renovações` : 'sem renovação prevista no ano'}>
        <CountUp delay={0.15} format={centsAsMoney} value={cents(sold + renewals)} />
      </HeroFigure>
      <HeroFigure icon={Receipt} label="Vendas" note={`${plural(totals.siteSales, 'pelo site', 'pelo site')} · ${plural(totals.sales - totals.siteSales, 'por fora', 'por fora')}`}>
        <CountUp delay={0.15} value={totals.sales} />
      </HeroFigure>
      <HeroFigure icon={Building2} label="Empresas que compraram" note={`${plural(active, 'empresa ativa', 'empresas ativas')} no portal`}>
        <CountUp delay={0.15} value={totals.companies} />
      </HeroFigure>
      <HeroFigure icon={Users} label="Pessoas nas vendas" note="a maior venda de cada empresa">
        <CountUp delay={0.15} value={totals.people} />
      </HeroFigure>
      <HeroFigure icon={Coins} label="Valor por pessoa" note="vendido no ano, por pessoa">
        {each === null ? '—' : <CountUp delay={0.15} format={centsAsMoney} value={cents(each)} />}
      </HeroFigure>
    </dl>
  </section>;
}

function HeroFigure({ icon: Icon, label, note, children }: { icon: LucideIcon; label: string; note: string; children: ReactNode }) {
  return <div className="grid content-start gap-1 rounded-xl bg-white/6 px-4 py-3 ring-1 ring-white/10 ring-inset">
    <dt className="flex items-center gap-1.5 text-xs font-medium text-white/65"><Icon aria-hidden="true" className="size-3.5 text-mint" />{label}</dt>
    <dd className="m-0 text-xl leading-tight font-semibold whitespace-nowrap tabular-nums sm:text-2xl">{children}</dd>
    <dd className="m-0 text-xs text-white/50">{note}</dd>
  </div>;
}
