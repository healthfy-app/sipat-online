import { lazy, Suspense, useEffect, useState } from 'react';
import { Link, NavLink, Route, Routes, useParams } from 'react-router-dom';
import { seeAsPartner } from '@/api';
import { CompanyDoorContext, type CompanyDoor } from '@/companies/companyDoor';
import { Button } from '@/components/ui/button';
import { PageBoundary } from '@/components/ErrorBoundary';
import LoadingState from '@/components/LoadingState';
import { reloadForNewVersion } from '@/lib/newVersion';
import { cn } from '@/lib/utils';
import { listPartners, type PartnerOverview } from './api';
import PartnerHomePage from './PartnerHomePage';
import { partnerSections } from './partnerSections';

const ReactionsPage = lazy(() => import('@/comments/likes/ReactionsPage').catch(reloadForNewVersion));
const PartnerTrainingsPage = lazy(() => import('./PartnerTrainingsPage').catch(reloadForNewVersion));
const PartnerPeoplePage = lazy(() => import('./PartnerPeoplePage').catch(reloadForNewVersion));
const PartnerChatPage = lazy(() => import('./PartnerChatPage').catch(reloadForNewVersion));

/** Seeing as a partner, the operation goes into no company from here: it has its own list of them. */
const noWay: CompanyDoor = () => null;

/**
 * The operation seeing a partner's portal as the partner does: every page it has (its companies, their trainings,
 * people, likes, comments and chat), only to read, and no way into its companies from here (the operation goes into
 * them by its own list). Its look is the partner's to change, and is not here.
 */
export default function PartnerSeeAsPage() {
  const { partnerId = '' } = useParams();
  const [partner, setPartner] = useState<PartnerOverview | null>(null);
  // every read of the pages below names the partner; it is set before they ask for anything
  const [ready, setReady] = useState(false);
  useEffect(() => {
    seeAsPartner(partnerId);
    setReady(true);
    return () => { seeAsPartner(null); setReady(false); };
  }, [partnerId]);
  useEffect(() => { listPartners().then(list => setPartner(list.find(item => item.id === partnerId) ?? null), () => undefined); }, [partnerId]);
  const base = `/platform/parceiros/${partnerId}/ver`;
  const tab = ({ isActive }: { isActive: boolean }) => cn('flex min-h-9 items-center gap-2 rounded-lg px-3 text-sm font-semibold no-underline transition-colors',
    isActive ? 'bg-accent text-accent-foreground' : 'text-muted-foreground hover:bg-accent hover:text-foreground');

  return (
    <div className="grid gap-4">
      <aside aria-label="Vendo como o parceiro" className="flex flex-wrap items-center justify-between gap-3 rounded-xl bg-warning-soft px-4 py-3 text-sm text-warning" role="status">
        <span><strong>Vendo como {partner ? <span data-no-translate>{partner.name}</span> : 'o parceiro'}</strong> · Só leitura: o portal como os gestores dele veem.</span>
        <Button asChild size="sm" variant="outline"><Link to="/platform/parceiros">Voltar aos parceiros</Link></Button>
      </aside>
      <nav aria-label="Páginas do parceiro" className="flex flex-wrap gap-1 rounded-xl bg-card p-1.5 shadow-card">
        {partnerSections.filter(section => !section.manages).map(section => (
          <NavLink className={tab} end={section.path === ''} key={section.path} to={`${base}${section.path}`}>
            <section.icon aria-hidden="true" className="size-4" />{section.label}
          </NavLink>
        ))}
      </nav>
      {ready && (
        <CompanyDoorContext.Provider value={noWay}>
          <PageBoundary><Suspense fallback={<LoadingState>Carregando...</LoadingState>}>
            <Routes>
              <Route element={<PartnerHomePage logo={partner?.logoReference} seeAs={partnerId} />} index />
              <Route element={<PartnerTrainingsPage />} path="conteudos" />
              <Route element={<PartnerPeoplePage />} path="colaboradores" />
              <Route element={<ReactionsPage description="O que as pessoas curtem e escrevem nos vídeos, nas empresas deste parceiro." eyebrow="Vendo como o parceiro" />} path="curtidas" />
              <Route element={<PartnerChatPage />} path="chat" />
            </Routes>
          </Suspense></PageBoundary>
        </CompanyDoorContext.Provider>
      )}
    </div>
  );
}
