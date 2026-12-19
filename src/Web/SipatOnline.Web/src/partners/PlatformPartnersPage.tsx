import { Building2, Eye, Link2, Plus, UserPlus, Users, X } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getPlatformDashboard, type PlatformCompanyOverview } from '@/api';
import CompanyAvatar from '@/companies/CompanyAvatar';
import { companyAddress } from '@/companies/CompanyAddress';
import { Button } from '@/components/ui/button';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { cnpjText } from '@/finance/format';
import LoadingState from '@/LoadingState';
import AddManagerDialog from './AddManagerDialog';
import { decidePartner, linkCompanyToPartner, listPartners, type PartnerOverview } from './api';
import PartnerRequests from './PartnerRequests';
import CreatePartnerDialog from './CreatePartnerDialog';
import LinkCompanyDialog from './LinkCompanyDialog';

type Action = { kind: 'create' } | { kind: 'manager' | 'link'; partner: PartnerOverview };

const count = (value: number, one: string, many: string) => `${value} ${value === 1 ? one : many}`;

/**
 * The operation's partners (resellers): one wide card each, with its companies under it, the way to see its panel as it
 * sees it, and to give it a manager or a company.
 */
export default function PlatformPartnersPage() {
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

  return (
    <Page>
      <PageHeader actions={<Button onClick={() => setAction({ kind: 'create' })}><Plus aria-hidden="true" />Novo parceiro</Button>}
        description="Revendedores da SIPAT Online: cada um com endereço e marca próprios, cuidando das empresas dele." eyebrow="Empresas" title="Parceiros" />
      {notice && <p className="m-0 rounded-md bg-success-soft px-3 py-2 text-sm font-medium text-success" role="status">{notice}</p>}
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      {!partners && !error && <LoadingState>Carregando os parceiros...</LoadingState>}
      {waiting.length > 0 && <PartnerRequests onDecide={decide} waiting={waiting} />}
      {partners?.length === 0 && waiting.length === 0 && <EmptyState action={<Button onClick={() => setAction({ kind: 'create' })}><Plus aria-hidden="true" />Novo parceiro</Button>}
        description="Um parceiro revende a SIPAT Online e cuida das empresas que contratou." title="Nenhum parceiro ainda" />}
      <div className="grid gap-3">
        {partners?.map(partner => {
          const own = companies.filter(company => company.partnerId === partner.id);
          return (
            <article aria-label={partner.name} className="grid gap-4 rounded-2xl bg-card p-5 shadow-card" key={partner.id}>
              <div className="flex flex-wrap items-center gap-x-6 gap-y-3">
                <CompanyAvatar className="size-14 rounded-xl p-1.5 text-base" logo={partner.logoReference} name={partner.name} />
                <div className="grid min-w-0 flex-[1_1_14rem] gap-0.5">
                  <div className="flex flex-wrap items-center gap-2">
                    <h2 className="m-0 truncate text-lg font-semibold tracking-tight">{partner.name}</h2>
                    {!partner.isActive && <span className="rounded-full bg-muted px-2 py-0.5 text-xs font-semibold text-muted-foreground">Inativo</span>}
                  </div>
                  <p className="m-0 truncate text-sm text-muted-foreground">
                    {companyAddress(partner.key).replace(/^https?:\/\//, '')}{partner.cnpj && ` · CNPJ ${cnpjText(partner.cnpj)}`}
                  </p>
                </div>
                <p className="m-0 flex flex-wrap gap-x-5 gap-y-1 text-sm text-muted-foreground">
                  <span className="flex items-center gap-1.5"><Building2 aria-hidden="true" className="size-4" />{count(partner.companies, 'empresa', 'empresas')}</span>
                  <span className="flex items-center gap-1.5"><Users aria-hidden="true" className="size-4" />{count(partner.people, 'pessoa', 'pessoas')}</span>
                  <span>{count(partner.managers, 'gestor', 'gestores')}</span>
                </p>
                <div className="flex flex-wrap gap-2 max-sm:w-full max-sm:[&>*]:flex-1">
                  <Button asChild variant="outline"><Link to={`/platform/parceiros/${partner.id}/ver`}><Eye aria-hidden="true" />Ver como o parceiro</Link></Button>
                  <Button onClick={() => setAction({ kind: 'manager', partner })} variant="outline"><UserPlus aria-hidden="true" />Gestor</Button>
                  <Button onClick={() => setAction({ kind: 'link', partner })} variant="outline"><Link2 aria-hidden="true" />Vincular empresa</Button>
                </div>
              </div>
              {own.length > 0 && <ul aria-label={`Empresas da ${partner.name}`} className="m-0 flex list-none flex-wrap gap-2 border-t border-border p-0 pt-4">
                {own.map(company => (
                  <li className="flex items-center gap-2 rounded-full bg-muted py-1 pr-1 pl-1.5 text-sm" key={company.id}>
                    <CompanyAvatar className="size-6 rounded-full p-0.5 text-[0.625rem]" logo={company.logoReference} name={company.name} />
                    <span className="font-medium">{company.name}</span>
                    <button aria-label={`Desvincular ${company.name}`} className="grid size-6 cursor-pointer place-items-center rounded-full border-0 bg-transparent text-muted-foreground hover:bg-card hover:text-destructive"
                      onClick={() => void unlink(company)} title="Desvincular do parceiro" type="button"><X aria-hidden="true" className="size-3.5" /></button>
                  </li>
                ))}
              </ul>}
            </article>
          );
        })}
      </div>
      {action?.kind === 'create' && <CreatePartnerDialog onClose={() => setAction(null)} onCreated={name => done(`${name} agora é parceiro da SIPAT Online.`)} />}
      {action?.kind === 'manager' && <AddManagerDialog onAdded={name => done(`${name} agora é gestor da ${action.partner.name}.`)} onClose={() => setAction(null)} partner={action.partner} />}
      {action?.kind === 'link' && <LinkCompanyDialog companies={companies} onClose={() => setAction(null)}
        onLinked={name => done(`${name} agora é da ${action.partner.name}.`)} partner={action.partner} />}
    </Page>
  );
}
