import { useEffect } from 'react';
import { useLocation } from 'react-router-dom';
import { clearCompanyAdministration } from './companyAccess';

/**
 * The operation's portal painted as a company (the operator administering it): every /platform screen needs the
 * operation's own look and data, so reaching one leaves the company and loads it fresh, as "Voltar à plataforma" does.
 */
export function LeaveCompanyPanel({ active }: { active: boolean }) {
  const location = useLocation();
  const leaving = active && /^\/platform(\/|$)/.test(location.pathname);
  useEffect(() => {
    if (!leaving) return;
    clearCompanyAdministration();
    window.location.assign(`${location.pathname}${location.search}${location.hash}`);
  }, [leaving, location.pathname, location.search, location.hash]);
  return null;
}
