import { useState } from 'react';
import type { CompanyPlan } from '@/api';
import { cn } from '@/lib/utils';
import { metal } from '@/plans/metal';
import type { PartnerPriceRow } from './api';

const plans: CompanyPlan[] = ['Bronze', 'Prata', 'Ouro', 'Diamante'];
const money = (value: number) => value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL', minimumFractionDigits: 0, maximumFractionDigits: 0 });

/**
 * The partner's table: for the size of company picked, what each plan costs the partner, what the same SIPAT costs on
 * the site, and what stays with the partner when it sells at the site's price. The fullest plan leaves the most, and
 * the card says so.
 */
export default function PartnerResaleTable({ prices }: { prices: PartnerPriceRow[] }) {
  const [people, setPeople] = useState(prices.find(row => row.people === 100)?.people ?? prices[0].people);
  const row = prices.find(item => item.people === people) ?? prices[0];
  const best = row.site.reduce((top, value, index) => (value - row.resale[index] > row.site[top] - row.resale[top] ? index : top), 0);
  return (
    <section aria-label="Tabela de revenda" className="grid gap-5 rounded-2xl bg-card p-6 shadow-card max-sm:p-4">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div className="grid gap-1">
          <p className="m-0 text-[0.6875rem] font-bold tracking-[0.08em] text-primary uppercase">Só para parceiros</p>
          <h2 className="m-0 text-lg font-semibold tracking-tight">Sua tabela de revenda</h2>
          <p className="m-0 text-sm text-muted-foreground">Por SIPAT, com 30 dias de acesso. O preço ao seu cliente é você quem define.</p>
        </div>
        <label className="flex items-center gap-2 text-sm font-medium">
          Empresa com até
          <select className="h-10 cursor-pointer rounded-lg border border-input bg-background px-3 text-sm font-semibold tabular-nums focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
            onChange={event => setPeople(Number(event.target.value))} value={people}>
            {prices.map(item => <option key={item.people} value={item.people}>{item.people.toLocaleString('pt-BR')} pessoas</option>)}
          </select>
        </label>
      </div>
      <div className="grid grid-cols-4 gap-3 max-[980px]:grid-cols-2 max-[520px]:grid-cols-1">
        {plans.map((plan, index) => {
          const stays = row.site[index] - row.resale[index];
          return (
            <div className={cn('grid gap-3 rounded-xl border border-border p-4 transition-shadow duration-200 hover:shadow-card', index === best && 'border-transparent ring-2 ring-primary/50')} key={plan}>
              <div className="flex items-center justify-between gap-2">
                <span className={cn('rounded-full px-3 py-1 text-xs font-bold', metal[plan])}>{plan}</span>
                {index === best && <span className="text-[0.6875rem] font-bold tracking-[0.06em] text-primary uppercase">Maior margem</span>}
              </div>
              <div className="grid gap-0.5">
                <span className="text-xs text-muted-foreground">Você paga</span>
                <strong className="text-2xl font-semibold tracking-tight tabular-nums" key={`${plan}-${people}`}>{money(row.resale[index])}</strong>
              </div>
              <dl className="m-0 grid gap-1 border-t border-border pt-3 text-sm">
                <div className="flex justify-between gap-2"><dt className="text-muted-foreground">No site</dt><dd className="m-0 tabular-nums">{money(row.site[index])}</dd></div>
                <div className="flex justify-between gap-2 font-semibold text-success"><dt>Fica com você</dt><dd className="m-0 tabular-nums">{money(stays)}</dd></div>
              </dl>
            </div>
          );
        })}
      </div>
    </section>
  );
}
