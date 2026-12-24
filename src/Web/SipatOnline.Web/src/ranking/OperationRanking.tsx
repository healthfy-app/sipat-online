import { ArrowUpRight, Eye } from 'lucide-react';
import { getCompanyAdministrationId, partnerActing, type TenantBranding } from '@/api';
import RankingPage from './RankingPage';
import { PageContent } from '@/components/ui/page';

/**
 * The games ranking for the operation, or the partner's manager, inside a company (/admin/ranking): the page the
 * company's people see, as they see it, inside the panel; the company's own administrators go to that page itself
 * (/learning/ranking). The numbers of every game and question stay in the operation's own page of the company, one
 * click away.
 */
export default function OperationRanking({ tenant }: { tenant: TenantBranding }) {
  const companyId = getCompanyAdministrationId();
  return <PageContent>
    <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
      <p className="m-0 flex items-center gap-2 text-sm text-muted-foreground">
        <Eye aria-hidden="true" className="size-4 shrink-0" />Como as pessoas da empresa veem o ranking.
      </p>
      {/* a page of the operation's address: it is opened anew, out of the company's administration */}
      {companyId && !partnerActing() && <a className="inline-flex min-h-9 items-center gap-1.5 text-sm font-semibold text-primary no-underline hover:underline"
        href={`/platform/companies/${encodeURIComponent(companyId)}/ranking`}>
        Ver os números de cada jogo<ArrowUpRight aria-hidden="true" className="size-4" />
      </a>}
    </div>
    <div className="overflow-hidden rounded-3xl">
      <RankingPage asOperation brandColor={tenant.primaryColor} embedded tenantLogo={tenant.logoReference} tenantName={tenant.tenantName} />
    </div>
  </PageContent>;
}
