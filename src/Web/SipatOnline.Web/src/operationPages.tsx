import { lazy, type ReactNode } from 'react';
import { Navigate, Route } from 'react-router-dom';
import { reloadForNewVersion } from './lib/newVersion';

const ReactionsPage = lazy(() => import('./comments/ReactionsPage').catch(reloadForNewVersion));
const FinancePage = lazy(() => import('./finance/FinancePage').catch(reloadForNewVersion));

/**
 * The operation's screens over every company: what was sold (and the address its sales had before), and what is liked and said. They ask the app for
 * nothing but the door: `operated` is the app's guard, which shows a page only on the operation's own address.
 */
export function operationPages(operated: (page: ReactNode) => ReactNode) {
  return <>
    <Route path="/platform/orcamentos" element={operated(<Navigate replace to="/platform/financeiro?aba=vendas" />)} />
    <Route path="/platform/curtidas" element={operated(<ReactionsPage />)} />
    <Route path="/platform/financeiro" element={operated(<FinancePage />)} />
  </>;
}
