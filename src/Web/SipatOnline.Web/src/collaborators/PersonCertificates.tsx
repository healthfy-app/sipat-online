import { Award, Download, ExternalLink } from 'lucide-react';
import { useEffect, useState } from 'react';
import { certificatePdfUrl, listPersonCertificates, type CertificatePerson, type PersonCertificate } from '@/api';
import { Badge } from '@/components/ui/badge';
import { buttonVariants } from '@/components/ui/button';
import { brasiliaDay } from '@/lib/format';
import { cn } from '@/lib/utils';
import { getErrorMessage } from '@/lib/errorMessage';

// the date printed on the certificate: the day in Brasília
export const issuedOn = brasiliaDay;
const small = cn(buttonVariants({ variant: 'outline', size: 'sm' }), 'no-underline');

/** Ver (the browser's viewer, in a new tab) and Baixar of one certificate. */
export function CertificateActions({ certificate, name }: { certificate: PersonCertificate; name: string }) {
  return <span className="inline-flex gap-1.5">
    <a aria-label={`Ver o certificado de ${certificate.eventTitle} de ${name}`} className={small}
      href={certificatePdfUrl(certificate.id, true)} rel="noopener noreferrer" target="_blank"><ExternalLink aria-hidden="true" />Ver</a>
    <a aria-label={`Baixar o certificado de ${certificate.eventTitle} de ${name}`} className={small}
      href={certificatePdfUrl(certificate.id)}><Download aria-hidden="true" />Baixar</a>
  </span>;
}

export function CertificateTraining({ certificate }: { certificate: PersonCertificate }) {
  return <span className="flex min-w-0 items-center gap-2"><Award aria-hidden="true" className="size-4 shrink-0 text-primary" />
    <span className="truncate" data-no-translate>{certificate.eventTitle}</span>
    {certificate.isDemonstration && <Badge variant="neutral">Demonstrativo</Badge>}</span>;
}

/** The certificates of one person, fetched when the line is opened (and kept while the filters stay). */
export function PersonList({ person, training, cache }: {
  person: CertificatePerson; training: string | null; cache: Map<string, PersonCertificate[]>;
}) {
  const [list, setList] = useState(() => cache.get(person.participantId) ?? null);
  const [error, setError] = useState('');
  useEffect(() => {
    if (list) return;
    let current = true;
    listPersonCertificates(person.participantId, training).then(
      found => { cache.set(person.participantId, found); if (current) setList(found); },
      failure => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, [cache, list, person.participantId, training]);
  if (error) return <p className="m-0 px-2 py-1.5 text-sm text-destructive" role="alert">{error}</p>;
  if (!list) return <p className="m-0 px-2 py-1.5 text-sm text-muted-foreground">Carregando certificados...</p>;
  return <ul aria-label={`Certificados de ${person.participantName}`} className="m-0 grid list-none gap-1 rounded-md border border-border bg-card p-1.5">
    {list.map(certificate => <li className="flex flex-wrap items-center gap-x-4 gap-y-1.5 rounded px-2 py-1.5 hover:bg-muted/60" key={certificate.id}>
      <span className="min-w-0 flex-1"><CertificateTraining certificate={certificate} /></span>
      <span className="text-xs tabular-nums text-muted-foreground">Emitido em {issuedOn(certificate.issuedAt)}</span>
      <CertificateActions certificate={certificate} name={person.participantName} />
    </li>)}
  </ul>;
}
