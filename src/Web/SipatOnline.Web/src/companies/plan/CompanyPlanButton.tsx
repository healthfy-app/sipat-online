import { useState } from 'react';
import type { CompanyPlan } from '@/api';
import { cn } from '@/lib/utils';
import CompanyPlanDialog from './CompanyPlanDialog';
import { PlanBadge } from './PlanSelect';

/** The plan of the company, for the operator: a badge that opens the window where it is changed. */
export default function CompanyPlanButton({ companyId, plan, onChanged, compact = false }: {
  companyId: string; plan: CompanyPlan; onChanged: (plan: CompanyPlan) => void; /** A narrower badge, for a line it shares with the term. */ compact?: boolean;
}) {
  const [open, setOpen] = useState(false);
  return <>
    <button aria-label={`Plano da empresa: ${plan}. Alterar`} className="m-0 shrink-0 justify-self-start border-0 bg-transparent p-0" onClick={() => setOpen(true)} type="button">
      <PlanBadge className={cn('cursor-pointer hover:brightness-95', compact && 'gap-1 px-1.5')} plan={plan} />
    </button>
    {open && <CompanyPlanDialog companyId={companyId} onChanged={chosen => { onChanged(chosen); setOpen(false); }} onClose={() => setOpen(false)} plan={plan} />}
  </>;
}
