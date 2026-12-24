import { Award, MoreHorizontal } from 'lucide-react';
import type { PlatformCompanyOverview } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { PageHeader } from '@/components/ui/page';
import CompanyAddress from '@/companies/CompanyAddress';
import CompanyAvatar from '@/companies/CompanyAvatar';

export default function CompanyHeader({ companyName, companyKey, overview, loading, onCertificateLogo }: {
  companyName: string; companyKey: string | undefined; overview: PlatformCompanyOverview | null; loading: boolean;
  /** Absent on a plan without a logo of its own on the certificate. */
  onCertificateLogo?: () => void;
}) {
  return (
    <div className="flex flex-wrap items-center gap-4">
      {companyName && <CompanyAvatar className="size-12 text-base" logo={overview?.logoReference} name={companyName} />}
      <PageHeader
        actions={(
          <>
            {onCertificateLogo && <DropdownMenu modal={false}>
              <DropdownMenuTrigger asChild><Button variant="outline"><MoreHorizontal /> Mais</Button></DropdownMenuTrigger>
              <DropdownMenuContent>
                <DropdownMenuItem onSelect={onCertificateLogo}><Award /> Logo do certificado</DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>}
          </>
        )}
        badge={overview && (overview.isActive
          ? <span className="inline-flex items-center gap-1.5 text-sm text-muted-foreground"><span aria-hidden="true" className="size-1.5 rounded-full bg-success" />Ativa</span>
          : <Badge variant="warning">Inativa</Badge>)}
        className="flex-1 items-center"
        description={companyKey !== undefined ? <CompanyAddress className="text-sm" companyKey={companyKey} /> : 'Carregando dados da empresa...'}
        title={companyName ? <span data-no-translate>{companyName}</span> : loading ? 'Carregando empresa...' : 'Empresa'}
      />
    </div>
  );
}
