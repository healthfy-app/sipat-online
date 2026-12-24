import { Award, ChevronDown, ExternalLink } from 'lucide-react';
import { certificatePdfUrl, type CompanyCertificate } from '@/api';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { brasiliaDay } from '@/lib/format';
import { cn } from '@/lib/utils';

// the date printed on the certificate: the day in Brasília
const issuedOn = brasiliaDay;

/** The medal of a certificate: a green coin with a ring, so two of them overlap cleanly. */
function Medal() {
  return (
    <span aria-hidden="true" className="grid size-6 shrink-0 place-items-center rounded-full bg-accent text-primary ring-2 ring-card">
      <Award className="size-3.5! text-primary!" />
    </span>
  );
}

const pill = cn(
  'm-0 inline-flex min-w-0 items-center gap-2 rounded-full border border-border bg-card py-1 pl-1 text-left no-underline',
  'cursor-pointer transition-colors hover:border-primary/40 hover:bg-accent data-[state=open]:border-primary/40 data-[state=open]:bg-accent',
  'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
);

/**
 * A person's certificates in the table, shown as what they are: the certificate itself (its medal and the date it was
 * issued; the training is the one chosen at the top, and its name is in the tooltip), which opens in a new tab (the
 * browser's viewer downloads it from there). Several make one pill that lists them by name.
 */
export function PersonCertificates({ certificates, name }: { certificates: readonly CompanyCertificate[]; name: string }) {
  if (certificates.length === 0) return <span className="text-muted-foreground">—</span>;
  if (certificates.length === 1) {
    const [certificate] = certificates;
    return (
      <a aria-label={`Ver o certificado de ${certificate.eventTitle} de ${name}`} className={cn(pill, 'whitespace-nowrap pr-3 text-[0.8125rem] font-semibold tabular-nums text-foreground')}
        href={certificatePdfUrl(certificate.id, true)} rel="noopener noreferrer" target="_blank"
        title={`${certificate.eventTitle} · emitido em ${issuedOn(certificate.issuedAt)}${certificate.isDemonstration ? ' · demonstrativo' : ''}`}>
        <Medal />
        {issuedOn(certificate.issuedAt)}
      </a>
    );
  }
  return (
    <DropdownMenu modal={false}>
      <DropdownMenuTrigger asChild>
        <button aria-label={`Certificados de ${name}`} className={cn(pill, 'whitespace-nowrap pr-2.5 text-[0.8125rem] font-semibold text-foreground')} type="button">
          <span className="flex -space-x-2.5"><Medal /><Medal /></span>
          {certificates.length} certificados
          <ChevronDown aria-hidden="true" className="size-3.5 text-muted-foreground" />
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent className="w-[min(21rem,calc(100vw-1.5rem))]">
        <DropdownMenuLabel className="truncate">Certificados de <span data-no-translate>{name}</span></DropdownMenuLabel>
        {certificates.map(certificate => (
          <DropdownMenuItem asChild key={certificate.id}>
            <a className="no-underline" href={certificatePdfUrl(certificate.id, true)} rel="noopener noreferrer" target="_blank">
              <Medal />
              <span className="grid min-w-0 flex-1 leading-tight">
                <span className="truncate font-semibold text-foreground" data-no-translate>{certificate.eventTitle}</span>
                <span className="text-xs tabular-nums text-muted-foreground">Emitido em {issuedOn(certificate.issuedAt)}</span>
              </span>
              <ExternalLink aria-hidden="true" />
            </a>
          </DropdownMenuItem>
        ))}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
