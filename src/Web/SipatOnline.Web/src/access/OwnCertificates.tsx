import { useEffect, useState } from 'react';
import { Award, Download, Eye } from 'lucide-react';
import { issueCertificate, listCertificates, type CertificateEligibility } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { cascade } from '@/ui/motion';

const day = (moment: string) => new Date(moment).toLocaleDateString('pt-BR', { timeZone: 'UTC' });

/**
 * The certificates of whoever is signed in, as rows to see and download: all that is left to a collaborator once the
 * company's SIPAT is over. A training they finished without a certificate still gives it; one they did not finish says so.
 */
export default function OwnCertificates() {
  const [items, setItems] = useState<CertificateEligibility[] | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState('');
  const [reads, setReads] = useState(0);

  useEffect(() => {
    let current = true;
    listCertificates().then(
      found => { if (current) { setItems(found); setError(''); } },
      () => { if (current) setError('Não foi possível carregar os seus certificados.'); });
    return () => { current = false; };
  }, [reads]);

  async function issue(item: CertificateEligibility) {
    setBusy(item.sipatEventId); setError('');
    try {
      const certificate = await issueCertificate(item.sipatEventId);
      setItems(now => now?.map(value => value.sipatEventId === item.sipatEventId ? { ...value, certificate } : value) ?? null);
    } catch {
      setError('Não foi possível emitir o certificado. Tente de novo.');
    } finally { setBusy(''); }
  }

  if (error && !items) return <div className="grid justify-items-center gap-3" role="alert">
    <p className="m-0 text-sm text-destructive">{error}</p>
    <Button onClick={() => { setError(''); setReads(value => value + 1); }} size="sm" variant="outline">Tentar novamente</Button>
  </div>;
  if (!items) return <p className="m-0 text-sm text-muted-foreground" role="status">Carregando os seus certificados...</p>;
  if (items.length === 0) return <p className="m-0 rounded-lg bg-muted/60 px-4 py-3 text-sm text-muted-foreground">Não há certificado no seu nome nesta SIPAT.</p>;

  return <div className="grid w-full gap-2">
    {error && <p className="m-0 text-sm text-destructive" role="alert">{error}</p>}
    <ul aria-label="Seus certificados" className={cn('m-0 grid list-none gap-2 p-0 text-left', cascade)}>
      {items.map(item => {
        const certificate = item.certificate;
        const pdf = certificate ? `/api/learning/certificates/${certificate.id}/pdf` : '';
        return <li className="flex flex-wrap items-center gap-x-3 gap-y-2.5 rounded-xl border border-border bg-background px-4 py-3" key={item.sipatEventId}>
          <span aria-hidden="true" className={cn('grid size-10 shrink-0 place-items-center rounded-full', certificate ? 'bg-success-soft text-success' : 'bg-muted text-muted-foreground')}>
            <Award className="size-5" />
          </span>
          <span className="grid min-w-0 flex-[1_1_10rem] gap-0.5">
            <strong className="text-sm leading-snug font-semibold [overflow-wrap:anywhere]">{item.eventTitle}</strong>
            <span className="text-xs text-muted-foreground tabular-nums">
              {certificate ? `Emitido em ${day(certificate.issuedAt)}` : item.isEligible ? 'Concluído · certificado pronto para emitir' : 'Não concluído · sem certificado'}
            </span>
          </span>
          {certificate && <span className="flex gap-2 max-sm:w-full max-sm:[&>*]:flex-1">
            <Button asChild size="sm" variant="outline"><a href={`${pdf}?inline=true`} rel="noreferrer" target="_blank"><Eye aria-hidden="true" />Ver</a></Button>
            <Button asChild size="sm"><a href={pdf}><Download aria-hidden="true" />Baixar</a></Button>
          </span>}
          {!certificate && item.isEligible && <Button aria-busy={busy === item.sipatEventId} className="max-sm:w-full" disabled={!!busy} onClick={() => void issue(item)} size="sm">
            {busy === item.sipatEventId ? 'Emitindo...' : 'Emitir certificado'}
          </Button>}
        </li>;
      })}
    </ul>
  </div>;
}
