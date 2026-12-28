import { lazy, type ReactNode } from 'react';
import { Navigate, Route } from 'react-router-dom';
import CompanyContext from '@/companies/CompanyContext';
import { reloadForNewVersion } from '@/lib/newVersion';

const ReactionsPage = lazy(() => import('@/comments/likes/ReactionsPage').catch(reloadForNewVersion));
// the map brings the outline of every state: it is only read by who opens it
const MapPage = lazy(() => import('@/finance/map/MapPage').catch(reloadForNewVersion));
const FinancePage = lazy(() => import('@/finance/FinancePage').catch(reloadForNewVersion));
const EntriesPage = lazy(() => import('@/entries/EntriesPage').catch(reloadForNewVersion));
const DrawPage = lazy(() => import('@/draws/DrawPage').catch(reloadForNewVersion));
const CompanyFeaturesPage = lazy(() => import('@/companies/plan/CompanyFeaturesPage').catch(reloadForNewVersion));
const PlatformPartnersPage = lazy(() => import('@/partners/PlatformPartnersPage').catch(reloadForNewVersion));
const PartnerSeeAsPage = lazy(() => import('@/partners/PartnerSeeAsPage').catch(reloadForNewVersion));
const CompanyLifecyclePage = lazy(() => import('@/companies/lifecycle/CompanyLifecyclePage').catch(reloadForNewVersion));
const SipatCalendarPage = lazy(() => import('@/calendar/SipatCalendarPage').catch(reloadForNewVersion));

// the draw in the company's menu (only where it is on) goes with the draw's pages
export { default as DrawLink } from '@/draws/DrawLink';

/**
 * The operation's screens over every company (and the prize draw, with the switches of a company): the ones that came in
 * before paying, the map of where they are and of the market, what was sold (and the address its sales had before), and what is liked and said. They ask the app for nothing
 * but the door: `operated` is the app's guard, which shows a page only on the operation's own address.
 */
export function operationPages(operated: (page: ReactNode) => ReactNode, managed: (page: ReactNode) => ReactNode) {
  return <>
    <Route path="/platform/orcamentos" element={operated(<Navigate replace to="/platform/financeiro?aba=vendas" />)} />
    <Route path="/platform/pendentes" element={operated(<EntriesPage />)} />
    {/* every company's training on the days it has, month by month, and until when each company is open */}
    <Route path="/platform/calendario" element={operated(<SipatCalendarPage />)} />
    <Route path="/platform/curtidas" element={operated(<ReactionsPage />)} />
    <Route path="/platform/mapa" element={operated(<MapPage />)} />
    <Route path="/platform/financeiro" element={operated(<FinancePage />)} />
    {/* the partners (resellers), and the operation seeing a partner's panel as its managers do */}
    <Route path="/platform/parceiros" element={operated(<PlatformPartnersPage />)} />
    <Route path="/platform/parceiros/:partnerId/ver/*" element={operated(<PartnerSeeAsPage />)} />
    {/* the prize draw at the end of a training, and every switch of a company: the operation turns the draw on there */}
    <Route path="/admin/sorteio" element={managed(<DrawPage />)} />
    <Route path="/platform/companies/:companyId/sorteio" element={operated(<CompanyContext>{companyId => <DrawPage key={companyId} />}</CompanyContext>)} />
    <Route path="/platform/companies/:companyId/funcionalidades" element={operated(<CompanyContext>{companyId => <CompanyFeaturesPage companyId={companyId} key={companyId} />}</CompanyContext>)} />
    {/* where the company is on its path (Compra, Aberta, Encerrada...) and the moves from there */}
    <Route path="/platform/companies/:companyId/ciclo-de-vida" element={operated(<CompanyLifecyclePage />)} />
  </>;
}
