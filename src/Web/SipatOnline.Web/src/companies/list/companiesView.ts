import { daysUntil, warningDays } from '@/access/dates';
import type { PlatformCompanyOverview } from '@/api';
import type { useSort } from '@/components/ui/sort';
import type { CompanySortKey } from './CompaniesTable';

export type StatusFilter = 'all' | 'active' | 'demo' | 'inactive' | 'closed' | 'soon';

/** A client that is running: a demonstration is no client, and an inactive company is stopped. The numbers of the top are of these. */
export const isRunning = (company: PlatformCompanyOverview) => company.isActive && !company.isDemo;

/** A company that has a term: whether its last day is past, or comes within the week the panel already warns about. */
export function matchesStatus(company: PlatformCompanyOverview, filter: StatusFilter): boolean {
  if (filter === 'all') return true;
  if (filter === 'active') return company.isActive;
  if (filter === 'demo') return company.isActive && company.isDemo === true;
  if (filter === 'inactive') return !company.isActive;
  if (!company.accessUntil) return false;
  const left = daysUntil(company.accessUntil);
  return filter === 'closed' ? left < 0 : left >= 0 && left <= warningDays;
}

/** A copy of the list in the order asked for. */
export function sortCompanies(companies: PlatformCompanyOverview[], { key, direction }: Pick<ReturnType<typeof useSort<CompanySortKey>>, 'key' | 'direction'>) {
  return [...companies].sort((a, b) => {
    // whatever the order asked for, the inactive ones come after the ones that are running
    if (key !== 'status' && a.isActive !== b.isActive) return a.isActive ? -1 : 1;
    const comparison = key === 'participants' ? a.employeeCount - b.employeeCount
        : key === 'status' ? Number(a.isActive) - Number(b.isActive)
          : a.name.localeCompare(b.name, 'pt-BR');
    return direction === 'ascending' ? comparison : -comparison;
  });
}
