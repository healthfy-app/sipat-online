import { Plus } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { getPlatformDashboard, type PlatformCompanyOverview } from '@/api';
import { companyPeopleViews } from '@/companies/people/companyPeopleViews';
import { groupStep } from '@/companies/people/peopleSteps';
import { Button } from '@/components/ui/button';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import LoadingState from '@/components/LoadingState';
import { DoneNote, ErrorNote } from '@/components/ui/note';
import { DrillPanel, type DrillViews } from '@/drill/DrillPanel';
import { useDrill } from '@/drill/useDrill';
import AddManagerDialog from './AddManagerDialog';
import { decidePartner, linkCompanyToPartner, listPartners, type PartnerOverview } from './api';
import { PartnerManagers } from './drill/PartnerManagers';
import { managersKind, managersStep } from './drill/partnerSteps';
import PartnerRequests from './PartnerRequests';
import CreatePartnerDialog from './CreatePartnerDialog';
import LinkCompanyDialog from './LinkCompanyDialog';
import PlatformPartnerCard from './PlatformPartnerCard';
import { getErrorMessage } from '@/lib/errorMessage';

type Action = { kind: 'create' } | { kind: 'manager' | 'link'; partner: PartnerOverview };

/**
 * The operation's partners (resellers): one wide card each, with its companies under it, the way to see its panel as it
 * sees it, and to give it a manager or a company. Its people open by company, and its managers by name.
 */
export default function PlatformPartnersPage() {
  const drill = useDrill();
  const [all, setPartners] = useState<PartnerOverview[] | null>(null);
  // who asked on the site and still waits has its own list, above: it is not a partner until the operation says so
  const waiting = all?.filter(partner => partner.awaitingApproval) ?? [];
  const partners = all?.filter(partner => !partner.awaitingApproval) ?? null;
  const [companies, setCompanies] = useState<PlatformCompanyOverview[]>([]);
  const [action, setAction] = useState<Action | null>(null);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const load = useCallback(() => Promise.all([listPartners(), getPlatformDashboard()]).then(([list, all]) => {
    setPartners(list); setCompanies(all);
  }, failure => setError(getErrorMessage(failure))), []);
  useEffect(() => { void load(); }, [load]);

  const done = async (message: string) => { setAction(null); setNotice(message); setError(''); await load(); };
  const decide = async (partner: PartnerOverview, approve: boolean) => {
    try {
      await decidePartner(partner.id, approve);
      await done(approve ? `${partner.name} agora é parceiro da SIPAT Online. O gestor foi avisado por e-mail.` : `O pedido da ${partner.name} foi recusado.`);
    } catch (failure) { setError(getErrorMessage(failure)); }
  };
  const unlink = async (company: PlatformCompanyOverview) => {
    if (!window.confirm(`Desvincular a ${company.name} do parceiro? Os gestores dele deixam de entrar nela.`)) return;
    try { await linkCompanyToPartner(company.id, null); await done(`${company.name} não é mais de um parceiro.`); } catch (failure) { setError(getErrorMessage(failure)); }
  };

  const companiesOf = (partner: PartnerOverview) => companies.filter(company => company.partnerId === partner.id);
  const partnerOf = (partnerId: string) => partners?.find(partner => partner.id === partnerId);
  const views: DrillViews = {
    ...companyPeopleViews(drill, companies, partnerId => {
      const partner = partnerOf(partnerId);
      return partner ? { title: 'Pessoas', description: <><span data-no-translate>{partner.name}</span> · <span>Com acesso ativo</span></>, companies: companiesOf(partner) } : null;
    }),
    [managersKind]: partnerId => {
      const partner = partnerOf(partnerId);
      return partner ? { title: 'Gestores', description: <span data-no-translate>{partner.name}</span>, body: <PartnerManagers partnerId={partner.id} /> } : null;
    },
  };

  return (
    <Page>
      <PageHeader actions={<Button onClick={() => setAction({ kind: 'create' })}><Plus aria-hidden="true" />Novo parceiro</Button>}
        description="Revendedores da SIPAT Online: cada um com endereço e marca próprios, cuidando das empresas dele." eyebrow="Empresas" title="Parceiros" />
      <DoneNote>{notice}</DoneNote>
      <ErrorNote>{error}</ErrorNote>
      {!partners && !error && <LoadingState>Carregando os parceiros...</LoadingState>}
      {waiting.length > 0 && <PartnerRequests onDecide={decide} waiting={waiting} />}
      {partners?.length === 0 && waiting.length === 0 && <EmptyState action={<Button onClick={() => setAction({ kind: 'create' })}><Plus aria-hidden="true" />Novo parceiro</Button>}
        description="Um parceiro revende a SIPAT Online e cuida das empresas que contratou." title="Nenhum parceiro ainda" />}
      <div className="grid gap-3">
        {partners?.map(partner => (
          <PlatformPartnerCard companies={companiesOf(partner)} key={partner.id} onAddManager={() => setAction({ kind: 'manager', partner })} onLink={() => setAction({ kind: 'link', partner })}
            onManagers={() => drill.open(managersStep(partner.id))} onPeople={() => drill.open(groupStep(partner.id))} onUnlink={company => void unlink(company)} partner={partner} />
        ))}
      </div>
      <DrillPanel drill={drill} views={views} />
      {action?.kind === 'create' && <CreatePartnerDialog onClose={() => setAction(null)} onCreated={name => done(`${name} agora é parceiro da SIPAT Online.`)} />}
      {action?.kind === 'manager' && <AddManagerDialog onAdded={name => done(`${name} agora é gestor da ${action.partner.name}.`)} onClose={() => setAction(null)} partner={action.partner} />}
      {action?.kind === 'link' && <LinkCompanyDialog companies={companies} onClose={() => setAction(null)}
        onLinked={name => done(`${name} agora é da ${action.partner.name}.`)} partner={action.partner} />}
    </Page>
  );
}
