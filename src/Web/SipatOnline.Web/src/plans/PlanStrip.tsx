import { ArrowRight } from 'lucide-react';
import { Link } from 'react-router-dom';
import { nextPlan, planOptions, planRank } from './planCatalog';
import { stage } from '@/learning/Stage';
import { cn } from '@/lib/utils';
import { usePlan } from './PlanContext';
import { PlanMedallion, UpgradeButton } from './PlanPieces';


/** The invitation to the next plan, across the top of a page. The top plan has nothing above it and sees none, as does who does not choose the plan. */
export default function PlanStrip({ comparing = false, className }: {
  /** It stands over the plans already compared: no link to them. */
  comparing?: boolean; className?: string;
}) {
  const { capabilities, companyName, buys } = usePlan();
  const plan = capabilities?.plan;
  const pitch = plan ? nextPlan[plan] : undefined;
  if (!plan || !pitch || !buys) return null;
  const above = planOptions[planRank(plan) + 1].id;
  return <aside aria-label={`Upgrade para o plano ${above}`} className={cn(stage, 'flex flex-wrap items-center gap-x-5 gap-y-4 rounded-2xl px-5 py-4', className)}>
    <PlanMedallion className="size-11 rounded-xl [&_svg]:size-6" plan={above} />
    <div className="grid min-w-0 flex-[1_1_20rem] gap-0.5">
      <strong className="text-base leading-snug font-semibold text-white">{pitch.title}</strong>
      <p className="m-0 text-sm leading-snug text-white/75">{pitch.text}</p>
    </div>
    <div className="flex flex-wrap items-center gap-x-4 gap-y-1 max-sm:w-full max-sm:flex-col-reverse max-sm:items-stretch">
      {!comparing && <Link className="inline-flex min-h-11 items-center justify-center gap-1.5 rounded-sm text-sm font-semibold text-white/85 no-underline underline-offset-4 hover:text-white hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white" to="/admin/plano">Comparar os planos <ArrowRight aria-hidden="true" className="size-4" /></Link>}
      <UpgradeButton companyName={companyName} plan={above}>Quero o {above}</UpgradeButton>
    </div>
  </aside>;
}
