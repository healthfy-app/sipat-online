import { useEffect, useState } from 'react';
import { issueCertificate, listCertificates, type CertificateEligibility } from './api';
import AchievementMark from './AchievementMark';
import { brasiliaDay, calendarDay, lastCalendarDay } from './lib/format';
import LoadingState from './LoadingState';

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
      <button className="button button-secondary" onClick={() => setRetry(value => value + 1)} type="button">Tentar novamente</button></div>}
    {!loading && !error && !items.length && <div className="empty-state"><p>Você ainda não tem um treinamento atribuído para certificação.</p></div>}
    <div className="grid grid-cols-[repeat(auto-fill,minmax(min(100%,300px),1fr))] gap-[1rem] motion-safe:animate-catalog-reveal max-[521px]:grid-cols-[minmax(0,1fr)]">{items.map(item => <article className="form-card" key={item.sipatEventId}>
      {period(item) && <p className="eyebrow">{period(item)}</p>}
      <h2>{item.eventTitle}</h2>
      {item.totalCourses > 0 && <p>{item.completedCourses} de {item.totalCourses} {item.totalCourses === 1 ? 'dia concluído' : 'dias concluídos'}</p>}
      {item.certificate ? <div className={`certificate-availability${fresh.includes(item.certificate.id) ? ' is-new' : ''}`}>
        <AchievementMark animate={fresh.includes(item.certificate.id)} />
        <p role="status">Certificado disponível</p>
        <p>{item.certificate.participantName} · {item.certificate.companyName}</p>
        <p>Emitido em {brasiliaDay(item.certificate.issuedAt)}</p>
        {item.certificate.isDemonstration && <p className="learning-demo-notice">Documento demonstrativo, sem comprovação de participação oficial.</p>}
        <a className="button button-primary" href={`/api/learning/certificates/${item.certificate.id}/pdf`}>Baixar certificado PDF</a>
        <small>Identificador: {item.certificate.id}</small>
      </div> : <>
        <p className="muted-copy">{item.isEligible ? 'Tudo pronto para emitir seu certificado.'
          : 'Assista aos vídeos que faltam. Cada vídeo conta quando você assiste quase até o fim.'}</p>
        <button className="button button-primary" aria-busy={busy === item.sipatEventId} disabled={!item.isEligible || !!busy} onClick={() => void issue(item)} type="button">
          {busy === item.sipatEventId ? 'Emitindo...' : 'Emitir certificado'}
        </button>
      </>}
    </article>)}</div>
  </section>;
}
