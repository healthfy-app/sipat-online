import { TriangleAlert, UserPlus } from 'lucide-react';
import { useState } from 'react';
import { Navigate, useLocation, useParams, useSearchParams } from 'react-router-dom';
import CompanyCertificateLogoPanel from '@/certificate/CompanyCertificateLogoPanel';
import { Button } from '@/components/ui/button';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { Page, PageContent } from '@/components/ui/page';
import AdministrationPanel from '@/coordination/AdministrationPanel';
import { planHas } from '@/plans/offers';
import { useUnitScope } from '@/trainings/audience/unitScope';
import CompanyCollaborators from './CompanyCollaborators';
import CompanyHeader from './CompanyHeader';
import CompanyPageDialogs from './CompanyPageDialogs';
import { useCompanyEmployees } from './useCompanyEmployees';
import { useCompanyOverview } from './useCompanyOverview';
import { useCompanyTasks } from './useCompanyTasks';

/**
 * One company, seen by the operator. The sidebar (CompanyNav) is the navigation of every company page and already
 * names the company and its plan; this page shows the company once, its main actions, and the section the sidebar
 * chose: its collaborators (default), of the unit chosen in the sidebar, or its administration.
 */
export default function CompanyPage() {
  const { companyId = '', section } = useParams<{ companyId: string; section?: string }>();
  const initialSearch = useSearchParams()[0].get('busca')?.trim() ?? '';
  const location = useLocation();
  const showingAdministration = section === 'administracao';
  const { place } = useUnitScope();
  const list = useCompanyEmployees(companyId, place, initialSearch);
  const { overview, summaryError, refresh } = useCompanyOverview(companyId);
  const tasks = useCompanyTasks(companyId, list, refresh);
  const [certificateLogoRequest, setCertificateLogoRequest] = useState(0);

  // the addresses from before the operation's pages were called as the portal's
  if (section === 'administradores' || section === 'participantes')
    return <Navigate replace to={`/platform/companies/${companyId}/${section === 'administradores' ? 'administracao' : 'colaboradores'}${location.search}`} />;

  const companyName = list.page?.companyName ?? overview?.name ?? '';
  const canSetCertificateLogo = !overview || planHas(overview.plan, 'certificate');
  const missingAdministrator = overview !== null && overview.administratorCount === 0;

  return (
    <PageContent>
      <Page>
        <CompanyHeader
          companyKey={list.page?.companyKey}
          companyName={companyName}
          loading={list.isLoading}
          onCertificateLogo={canSetCertificateLogo ? () => setCertificateLogoRequest((value) => value + 1) : undefined}
          overview={overview}
        />
        {canSetCertificateLogo && <CompanyCertificateLogoPanel companyId={companyId} openRequest={certificateLogoRequest} />}

        <DoneNote>{tasks.notice}</DoneNote>
        <ErrorNote>{summaryError}</ErrorNote>

        {/* without an administrator nobody in the company can run its SIPAT: the most urgent thing on the page */}
        {missingAdministrator && !showingAdministration && (
          <div className="flex flex-wrap items-center gap-3 rounded-lg border border-warning/40 bg-warning-soft px-4 py-3 text-warning" role="status">
            <TriangleAlert aria-hidden="true" className="size-5 shrink-0" />
            <p className="m-0 min-w-0 flex-1 text-sm font-medium">Esta empresa ainda não tem administrador. Sem ele, ninguém da empresa consegue cuidar dos treinamentos.</p>
            <Button onClick={() => tasks.setAddingAdmin(true)} size="sm"><UserPlus /> Adicionar administrador</Button>
          </div>
        )}

        {!showingAdministration ? (
          <CompanyCollaborators companyId={companyId} list={list} onCompanyChanged={refresh} overview={overview} tasks={tasks} />
        ) : (
          <AdministrationPanel company={{ id: companyId, name: companyName }} onChanged={() => { list.reload(); refresh(); }} />
        )}
      </Page>

      <CompanyPageDialogs companyId={companyId} companyName={companyName} list={list} onCompanyChanged={refresh} tasks={tasks} />
    </PageContent>
  );
}
