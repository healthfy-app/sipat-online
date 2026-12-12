import { lazy, type ReactNode } from 'react';
import { Navigate, Route } from 'react-router-dom';
import { reloadForNewVersion } from './lib/newVersion';

const FinancePage = lazy(() => import('./finance/FinancePage').catch(reloadForNewVersion));

/**
 * The operation's screen about what was sold, and the address the sales of the site had before it. They ask the app for
 * nothing but the door: `operated` is the app's guard, which shows a page only on the operation's own address.
 */
export function operationPages(operated: (page: ReactNode) => ReactNode) {
  return <>
    <Route path="/platform/orcamentos" element={operated(<Navigate replace to="/platform/financeiro?aba=vendas" />)} />
    <Route path="/platform/financeiro" element={operated(<FinancePage />)} />
  </>;
}
