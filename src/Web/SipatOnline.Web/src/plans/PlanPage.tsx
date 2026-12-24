import { Page, PageHeader } from '@/components/ui/page';
import { PlanBadge } from '@/companies/PlanSelect';
import { planInfo } from './planCatalog';
import { usePlan } from './PlanContext';
import PlanLadder from './PlanLadder';
import PlanStrip from './PlanStrip';

/** The company's plan and the ones above it. */
export default function PlanPage() {
  const { capabilities } = usePlan();
  const plan = capabilities?.plan ?? null;
  return <div className="page-content">
    <Page>
      <PageHeader badge={plan && <PlanBadge plan={plan} />} description={plan ? `Sua empresa está no plano ${planInfo(plan).label}.` : undefined} eyebrow="GESTÃO DA EMPRESA" title="Planos" />
      <PlanStrip comparing />
      <PlanLadder />
    </Page>
  </div>;
}
