import { ChevronDown } from 'lucide-react';
import { AnimatePresence, motion, useReducedMotion } from 'motion/react';
import { useState } from 'react';
import type { FinanceCompanyRow, FinanceReport } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { metal } from '@/plans/metal';
import { cascade } from '@/ui/motion';
import { money, perPerson, plural } from './format';
import { SaleLines, type SaleActions } from './SaleLines';

const medals = ['bg-signal text-forest', 'bg-[#dfe6e3] text-foreground', 'bg-[#f1d9c2] text-[#6b3c12]'];

const keyOf = (company: FinanceCompanyRow) => company.id ?? `gone:${company.name}`;

/** The plan as the platform shows it everywhere: in its metal. */
function PlanTag({ company }: { company: FinanceCompanyRow }) {
  return <>
    {company.plan && <span className={cn('rounded-full px-2 py-0.5 text-[0.6875rem] leading-4 font-semibold', metal[company.plan])}>{company.plan}</span>}
    {!company.id ? <Badge variant="neutral">Sem portal</Badge> : !company.isActive && <Badge variant="neutral">Inativa</Badge>}
    {company.isDemo && <Badge variant="neutral">Demonstração</Badge>}
  </>;
}

/**
 * Who paid in the year, from the one that paid the most: the people, the value of each one, what the site's table
 * would ask, and each sale behind the numbers. Below, the companies with nothing sold in the year, a button away
 * from their first sale.
 */
export function CompanyRows({ report, actions }: { report: FinanceReport; actions: SaleActions }) {
  const reduced = useReducedMotion();
  const sold = report.companies.filter(company => company.sales.length > 0);
  const idle = report.companies.filter(company => company.sales.length === 0 && company.id && !company.isDemo);
  const [open, setOpen] = useState<string | null>(null);
  const [showIdle, setShowIdle] = useState<boolean | null>(null);
  // with nothing sold yet, the companies to sell to are what there is to see
  const idleShown = showIdle ?? sold.length === 0;

  return <section aria-labelledby="finance-companies" className="grid gap-3">
    <header className="flex flex-wrap items-baseline justify-between gap-2">
      <h2 className="m-0 text-base font-semibold" id="finance-companies">Empresas · {report.year}</h2>
      <p className="m-0 text-[0.8125rem] text-muted-foreground">{plural(sold.length, 'empresa com venda', 'empresas com venda')} no ano</p>
    </header>
    {sold.length > 0 && <ol className={cn('m-0 grid list-none gap-2 p-0', cascade)}>
      {sold.map((company, index) => {
        const key = keyOf(company);
        const expanded = open === key;
        const panel = `finance-company-${index}`;
        const total = company.received + company.toReceive;
        const each = perPerson(total, company.people);
        return <li className="overflow-hidden rounded-lg bg-card shadow-card" key={key}>
          <button aria-controls={panel} aria-expanded={expanded}
            className="m-0 grid w-full cursor-pointer grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-x-4 gap-y-3 border-0 bg-transparent p-4 text-left transition-colors hover:bg-muted/40 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring max-sm:grid-cols-[auto_minmax(0,1fr)]"
            onClick={() => setOpen(expanded ? null : key)} type="button">
            <span className="flex items-center gap-3">
              <span className={cn('grid size-7 shrink-0 place-items-center rounded-full text-xs tabular-nums', index < medals.length ? cn('font-bold', medals[index]) : 'font-semibold text-muted-foreground')}>{index + 1}º</span>
              <CompanyAvatar name={company.name} />
            </span>
            <span className="grid min-w-0 gap-1">
              <span className="flex flex-wrap items-center gap-2">
                <strong className="truncate text-[0.9375rem] font-semibold">{company.name}</strong>
                <PlanTag company={company} />
              </span>
              <span className="text-[0.8125rem] text-muted-foreground">
                {plural(company.sales.length, 'venda', 'vendas')} · {plural(company.people, 'pessoa', 'pessoas')}{each !== null && ` · ${money(each)} por pessoa`}
              </span>
            </span>
            <span className="flex items-center gap-5 max-sm:col-span-2 max-sm:justify-between">
              <span className="grid min-w-24 justify-items-end gap-0.5 max-md:hidden">
                <span className="text-xs text-muted-foreground">Pelo site</span>
                <span className="text-sm font-medium tabular-nums">{company.sitePrice === null ? '—' : money(company.sitePrice)}</span>
              </span>
              <span className="grid min-w-40 justify-items-end gap-0.5 max-sm:min-w-0 max-sm:justify-items-start">
                <strong className="text-base font-semibold tabular-nums">{money(total)}</strong>
                <span className="text-xs text-muted-foreground">{company.toReceive > 0 ? `${money(company.toReceive)} a receber` : 'tudo recebido'}</span>
              </span>
              <ChevronDown aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform duration-200', expanded && 'rotate-180')} />
            </span>
          </button>
          <AnimatePresence initial={false}>
            {expanded && <motion.div animate={{ height: 'auto', opacity: 1 }} className="overflow-hidden" exit={{ height: 0, opacity: 0 }} id={panel}
              initial={reduced ? false : { height: 0, opacity: 0 }} transition={{ duration: 0.3, ease: [0.16, 1, 0.3, 1] }}>
              <div className="border-t border-border bg-muted/40 p-5"><SaleLines actions={actions} company={company} report={report} /></div>
            </motion.div>}
          </AnimatePresence>
        </li>;
      })}
    </ol>}
    {idle.length > 0 && <div className="grid gap-2">
      <button aria-expanded={idleShown} className="m-0 inline-flex w-max cursor-pointer items-center gap-1.5 rounded-md border-0 bg-transparent px-1 py-1 text-[0.8125rem] font-medium text-muted-foreground hover:text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
        onClick={() => setShowIdle(!idleShown)} type="button">
        <ChevronDown aria-hidden="true" className={cn('size-4 transition-transform duration-200', idleShown && 'rotate-180')} />
        {plural(idle.length, 'empresa', 'empresas')} sem venda em {report.year}
      </button>
      {idleShown && <ul className="m-0 grid list-none gap-2 p-0 sm:grid-cols-2 xl:grid-cols-3">
        {idle.map(company => <li className="flex items-center gap-3 rounded-lg bg-card p-3 shadow-card" key={keyOf(company)}>
          <CompanyAvatar name={company.name} />
          <span className="grid min-w-0 flex-1 gap-1">
            <strong className="truncate text-sm font-semibold">{company.name}</strong>
            <span className="flex flex-wrap items-center gap-1.5"><PlanTag company={company} /></span>
          </span>
          <Button aria-label={`Registrar venda para a ${company.name}`} onClick={() => actions.onRegister(company)} size="sm" variant="outline">Registrar venda</Button>
        </li>)}
      </ul>}
    </div>}
  </section>;
}
