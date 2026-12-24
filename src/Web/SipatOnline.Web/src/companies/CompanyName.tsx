import { Link } from 'react-router-dom';
import type { PlatformCompanyOverview } from '@/api';
import { Badge } from '@/components/ui/badge';

/** The company's name in the list, which opens it, and beside it the mark of the ones that are only a demonstration. */
export function CompanyName({ company }: { company: Pick<PlatformCompanyOverview, 'id' | 'name' | 'isDemo'> }) {
  return <div className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
    <Link
      aria-label={`Abrir empresa ${company.name}`}
      className="min-w-0 truncate font-extrabold tracking-[-0.01em] text-foreground no-underline hover:underline"
      onClick={(event) => event.stopPropagation()}
      to={`/platform/companies/${company.id}`}
    >
      <span data-no-translate>{company.name}</span>
    </Link>
    {company.isDemo && <Badge variant="outline">Demonstração</Badge>}
  </div>;
}
