import { useEffect, useState } from 'react';
import { issueCertificate, listCertificates, type CertificateEligibility } from './api';
import AchievementMark from './AchievementMark';
import { brasiliaDay, calendarDay, lastCalendarDay } from './lib/format';
import LoadingState from './LoadingState';
import LearnerButton, { LearnerLink } from './learning/LearnerButton';
import { cn } from './lib/utils';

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

/** The issued certificate; one this device had not shown yet arrives dressed in the colours of the brand. */
function Available({ certificate, isNew }: { certificate: NonNullable<CertificateEligibility['certificate']>; isNew: boolean }) {
  const line = cn('m-0', isNew && 'text-white/82');
  return <div className={cn('grid [align-content:start] gap-[0.75rem]', isNew && 'rounded-[16px] px-[1.25rem] pt-[1.1rem] pb-[1.25rem] text-white [background:linear-gradient(120deg,var(--color-forest),var(--color-forest-deep))]')}
    data-new={isNew || undefined}>
    <AchievementMark animate={isNew} className={cn('my-[0.5rem] size-[4rem]', isNew && 'mt-0 mb-[0.25rem] text-mint')} />
    <p className={cn('m-0 font-[650] text-[var(--green)]', isNew && "relative [justify-self:start] pb-[0.4rem] text-[1.0625rem] text-white after:absolute after:right-0 after:bottom-0 after:left-0 after:h-[2px] after:origin-left after:rounded-full after:bg-signal after:content-[''] motion-safe:after:animate-brand-line motion-safe:after:[animation-delay:500ms]")} role="status">Certificado disponível</p>
    <p className={line}>{certificate.participantName} · {certificate.companyName}</p>
    <p className={line}>Emitido em {brasiliaDay(certificate.issuedAt)}</p>
    {certificate.isDemonstration && <p className={cn('m-0 rounded-[0.5rem] border border-solid border-[var(--line)] bg-[var(--surface-soft)] p-[0.75rem] text-[0.875rem] leading-[1.5] text-[var(--ink)] max-[681px]:text-[0.62rem]', isNew && 'text-white/82')}>Documento demonstrativo, sem comprovação de participação oficial.</p>}
    <LearnerLink className={cn(isNew && 'border-transparent bg-signal text-forest-deep hover:text-white')} href={`/api/learning/certificates/${certificate.id}/pdf`} variant="primary">Baixar certificado PDF</LearnerLink>
    <small className={cn(isNew && 'text-white/82')}>Identificador: {certificate.id}</small>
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
      .catch((failure: unknown) => { if (current) setError(failure instanceof Error ? failure.message : 'Não foi possível carregar os certificados.'); })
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
      setError(failure instanceof Error ? failure.message : 'Não foi possível emitir o certificado.');
    } finally { setBusy(''); }
  }
  return <section className="page-content">
    <header className="page-heading"><div><p className="eyebrow">SUA PARTICIPAÇÃO</p><h1>Meus certificados</h1>
      <p className="muted-copy">Cada treinamento tem o seu certificado. Assista a todos os vídeos de todos os dias do treinamento para emitir o seu. Jogos são opcionais.</p>
    </div></header>
    {loading && <LoadingState>Carregando certificados...</LoadingState>}
    {error && <div className="form-error" role="alert"><p>{error}</p>
      <LearnerButton onClick={() => setRetry(value => value + 1)}>Tentar novamente</LearnerButton></div>}
    {!loading && !error && !items.length && <div className="empty-state"><p>Você ainda não tem um treinamento atribuído para certificação.</p></div>}
    <div className="grid grid-cols-[repeat(auto-fill,minmax(min(100%,300px),1fr))] gap-[1rem] motion-safe:animate-catalog-reveal max-[521px]:grid-cols-[minmax(0,1fr)]">{items.map(item => <article className="form-card" key={item.sipatEventId}>
      {period(item) && <p className="eyebrow">{period(item)}</p>}
      <h2>{item.eventTitle}</h2>
      {item.totalCourses > 0 && <p>{item.completedCourses} de {item.totalCourses} {item.totalCourses === 1 ? 'dia concluído' : 'dias concluídos'}</p>}
      {item.certificate ? <Available certificate={item.certificate} isNew={fresh.includes(item.certificate.id)} /> : <>
        <p className="muted-copy">{item.isEligible ? 'Tudo pronto para emitir seu certificado.'
          : 'Assista aos vídeos que faltam. Cada vídeo conta quando você assiste quase até o fim.'}</p>
        <LearnerButton aria-busy={busy === item.sipatEventId} disabled={!item.isEligible || !!busy} onClick={() => void issue(item)} variant="primary">
          {busy === item.sipatEventId ? 'Emitindo...' : 'Emitir certificado'}
        </LearnerButton>
      </>}
    </article>)}</div>
  </section>;
}
