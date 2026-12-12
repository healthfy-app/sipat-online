import { lazy, type ReactNode } from 'react';
import { Route } from 'react-router-dom';
import { reloadForNewVersion } from './lib/newVersion';

const SiteSalesPage = lazy(() => import('./siteSales/SiteSalesPage').catch(reloadForNewVersion));
const FinancePage = lazy(() => import('./finance/FinancePage').catch(reloadForNewVersion));

/**
 * The operation's screens about what was sold: the purchases and quotes of the site, and the finance. They ask the
 * app for nothing but the door: `operated` is the app's guard, which shows a page only on the operation's own address.
 */
export function operationPages(operated: (page: ReactNode) => ReactNode) {
  return <>
    <Route path="/platform/orcamentos" element={operated(<SiteSalesPage />)} />
    <Route path="/platform/financeiro" element={operated(<FinancePage />)} />
  </>;
}
