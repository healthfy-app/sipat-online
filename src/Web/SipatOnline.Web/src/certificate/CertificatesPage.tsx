import { useEffect, useState } from 'react';
import { issueCertificate, listCertificates, type CertificateEligibility } from '@/api';
import AchievementMark from './AchievementMark';
import { ErrorNote } from '@/components/ui/note';
import { DeadEnd } from '@/components/ui/page';
import { getErrorMessage } from '@/lib/errorMessage';
import { brasiliaDay, calendarDay, lastCalendarDay } from '@/lib/format';
import LoadingState from '@/components/LoadingState';
import LearnerButton, { LearnerLink } from '@/learning/LearnerButton';
import { cn } from '@/lib/utils';
import { certificatePdfUrl } from '@/api/certificates';

/** "09/11/2026 a 13/11/2026", or nothing when the SIPAT carries no dates. */
function period(item: CertificateEligibility): string | null {
  if (!item.startsAt || !item.endsAt || Number.isNaN(new Date(item.startsAt).getTime())) return null;
  // the end is the exclusive midnight after the last day: the certificate shows the last day, as the PDF does
  const start = calendarDay(item.startsAt);
  const end = new Date(item.endsAt) > new Date(item.startsAt) ? lastCalendarDay(item.endsAt) : start;
  return start === end ? start : `${start} a ${end}`;
}

/** The certificates this device already showed: one that is not among them is new, and arrives with the mark of the brand. */
const seenKey = 'sipat:certificates-seen';
function unseen(ids: string[]): string[] {
  try {
    const seen = JSON.parse(localStorage.getItem(seenKey) ?? '[]') as string[];
    localStorage.setItem(seenKey, JSON.stringify([...new Set([...seen, ...ids])]));
    return ids.filter(id => !seen.includes(id));
  } catch { return []; }
}

/** The small line over a title. */
const overline = 'm-0 text-[0.68rem] font-bold tracking-[0.14em] text-primary-strong';

/** Every card has the same six rows (period, title, days, situation, button, identifier), and cards side by side share them:
 * a title of two lines in one card moves the rows of its neighbours too, so the buttons stay on one line. */
const cardRows = 'row-span-6 grid grid-cols-[minmax(0,1fr)] grid-rows-subgrid gap-y-0';
/** The situation, the button and the identifier: the last three of those rows. */
const situationRows = 'row-span-3 grid grid-cols-[minmax(0,1fr)] grid-rows-subgrid gap-y-0';

/** The issued certificate; one this device had not shown yet arrives dressed in the colours of the brand. */
function Available({ certificate, isNew }: { certificate: NonNullable<CertificateEligibility['certificate']>; isNew: boolean }) {
  const line = cn('m-0', isNew && 'text-white/82');
  return <div className={cn(situationRows, isNew && 'rounded-[16px] px-[1.25rem] pt-[1.1rem] pb-[1.25rem] text-white [background:linear-gradient(120deg,var(--color-forest),var(--color-forest-deep))]')}
    data-new={isNew || undefined}>
    <div className="grid [align-content:start] gap-[0.75rem]">
      <AchievementMark animate={isNew} className={cn('my-[0.5rem] size-[4rem]', isNew && 'mt-0 mb-[0.25rem] text-mint')} />
      <p className={cn('m-0 font-[650] text-primary-strong', isNew && "relative [justify-self:start] pb-[0.4rem] text-[1.0625rem] text-white after:absolute after:right-0 after:bottom-0 after:left-0 after:h-[2px] after:origin-left after:rounded-full after:bg-signal after:content-[''] motion-safe:after:animate-brand-line motion-safe:after:[animation-delay:500ms]")} role="status">Certificado disponível</p>
      <p className={line} data-no-translate>{certificate.participantName} · {certificate.companyName}</p>
      <p className={line}>Emitido em {brasiliaDay(certificate.issuedAt)}</p>
      {certificate.isDemonstration && <p className={cn('m-0 rounded-[0.5rem] border border-solid border-border bg-muted p-[0.75rem] text-[0.875rem] leading-[1.5] text-foreground max-[681px]:text-[0.62rem]', isNew && 'text-white/82')}>Documento demonstrativo, sem comprovação de participação oficial.</p>}
    </div>
    <LearnerLink className={cn('mt-[1rem] self-start', isNew && 'border-transparent bg-signal text-forest-deep hover:text-white')} href={certificatePdfUrl(certificate.id, false, null)} variant="primary">Baixar certificado PDF</LearnerLink>
    <small className={cn('mt-[0.75rem]', isNew && 'text-white/82')}>Identificador: {certificate.id}</small>
  </div>;
}

export default function CertificatesPage() {
  const [items, setItems] = useState<CertificateEligibility[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState('');
  const [retry, setRetry] = useState(0);
  const [fresh, setFresh] = useState<string[]>([]);
  useEffect(() => {
    let current = true; setLoading(true); setError('');
    listCertificates().then(result => {
      if (!current) return;
      setItems(result);
      setFresh(unseen(result.flatMap(item => item.certificate ? [item.certificate.id] : [])));
    })
      .catch((failure: unknown) => { if (current) setError(getErrorMessage(failure, 'Não foi possível carregar os certificados.')); })
      .finally(() => { if (current) setLoading(false); });
    return () => { current = false; };
  }, [retry]);
  async function issue(item: CertificateEligibility) {
    setBusy(item.sipatEventId); setError('');
    try {
      const certificate = await issueCertificate(item.sipatEventId);
      setItems(current => current.map(value => value.sipatEventId === item.sipatEventId ? { ...value, certificate } : value));
      setFresh(unseen([certificate.id]));
    } catch (failure) {
      setError(getErrorMessage(failure, 'Não foi possível emitir o certificado.'));
    } finally { setBusy(''); }
  }
  return <section className="mx-auto w-[min(100%,68.75rem)] motion-safe:animate-surface-arrive">
    <header className="mb-[1.75rem] border-b border-border pb-[1.5625rem]">
      <p className={overline}>SUA PARTICIPAÇÃO</p>
      <h1 className="my-[0.5rem] text-[clamp(1.8rem,3vw,2.4rem)] tracking-[-0.055em]">Meus certificados</h1>
      <p className="mb-0 leading-[1.6] text-muted-foreground">Cada treinamento tem o seu certificado. Assista a todos os vídeos de todos os dias do treinamento para emitir o seu. Jogos são opcionais.</p>
    </header>
    {loading && <LoadingState>Carregando certificados...</LoadingState>}
    {error && <ErrorNote framed><p>{error}</p>
      <LearnerButton onClick={() => setRetry(value => value + 1)}>Tentar novamente</LearnerButton></ErrorNote>}
    {!loading && !error && !items.length && <DeadEnd message="Você ainda não tem um treinamento atribuído para certificação." />}
    <div className="grid grid-cols-[repeat(auto-fill,minmax(min(100%,300px),1fr))] gap-x-[1rem] motion-safe:animate-catalog-reveal max-[521px]:grid-cols-[minmax(0,1fr)]">{items.map(item => <article className={cn(cardRows, 'mb-[1rem] rounded-[0.625rem] border border-border bg-card p-[1.5rem] max-[681px]:px-[0.9375rem] max-[681px]:py-[1.125rem]')} key={item.sipatEventId}>
      <p className={cn(overline, period(item) && 'mb-[0.5rem]')}>{period(item)}</p>
      <h2 className="m-0" data-no-translate>{item.eventTitle}</h2>
      <p className="mt-[0.75rem] mb-[1rem]">{item.totalCourses > 0
        ? <>{item.completedCourses} de {item.totalCourses} {item.totalCourses === 1 ? 'dia concluído' : 'dias concluídos'}</>
        : item.certificate && 'Treinamento concluído'}</p>
      {item.certificate ? <Available certificate={item.certificate} isNew={fresh.includes(item.certificate.id)} /> : <div className={situationRows}>
        <p className="m-0 leading-[1.6] text-muted-foreground">{item.isEligible ? 'Tudo pronto para emitir seu certificado.'
          : 'Assista aos vídeos que faltam. Cada vídeo conta quando você assiste quase até o fim.'}</p>
        <LearnerButton className="mt-[1rem] self-start" aria-busy={busy === item.sipatEventId} disabled={!item.isEligible || !!busy} onClick={() => void issue(item)} variant="primary">
          {busy === item.sipatEventId ? 'Emitindo...' : 'Emitir certificado'}
        </LearnerButton>
      </div>}
    </article>)}</div>
  </section>;
}
