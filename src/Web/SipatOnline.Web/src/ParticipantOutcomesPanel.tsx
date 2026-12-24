import { useState } from 'react';
import { getCompanyAdministrationId, getParticipantOutcomes, type ParticipantOutcomes } from './api';
import CourseDialog from './CourseDialog';
import { classicButton } from './components/ui/button';
import { cn } from './lib/utils';

// this one sits in a design system dialog, where the old buttons kept their first measures: taller, larger letters
const historyButton = [
  'inline-flex min-h-11 cursor-pointer items-center justify-center gap-2 rounded-sm border border-transparent bg-transparent px-4 py-2',
  'text-[1rem] font-semibold text-muted-foreground disabled:cursor-not-allowed disabled:opacity-55',
  '[transition:transform_120ms_ease,background_120ms_ease,border-color_120ms_ease]',
  'motion-safe:[transition:background-color_140ms_ease,border-color_140ms_ease,color_140ms_ease,box-shadow_140ms_ease,transform_140ms_cubic-bezier(0.16,1,0.3,1)]',
  'hover:not-disabled:border-border hover:not-disabled:bg-muted focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-(--info)',
  'active:not-disabled:[transform:translateY(1px)] motion-safe:pointer-fine:hover:not-disabled:[transform:translateY(-1px)]',
  'motion-safe:pointer-fine:active:not-disabled:[transform:translateY(1px)]',
].join(' ');
import { brasiliaDay } from './lib/format';

/** `quiet` draws the trigger as a light link ("Histórico →") for lists where every row has one. */
export default function ParticipantOutcomesPanel({ participantId, participantName, companyId, quiet = false }: { participantId: string; participantName?: string; companyId?: string; quiet?: boolean }) {
  const [open, setOpen] = useState(false);
  const [data, setData] = useState<ParticipantOutcomes | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const certificateCompanyId = companyId ?? getCompanyAdministrationId();
  async function load() {
    setOpen(true);
    setBusy(true);
    setError('');
    setData(null);
    try { setData(await getParticipantOutcomes(participantId, companyId)); }
    catch (failure) { setError(getErrorMessage(failure, 'Não foi possível carregar os resultados.')); }
    finally { setBusy(false); }
  }
  return <>
    {quiet
      ? <button className="participant-outcomes-trigger inline-flex min-h-0 cursor-pointer items-center gap-1 rounded-md border-0 bg-transparent px-2.5 py-1.5 text-sm font-semibold text-primary hover:bg-accent"
        disabled={!participantId} onClick={(event) => { event.stopPropagation(); void load(); }} type="button">
        Histórico <span aria-hidden="true">→</span>
      </button>
      : <button className={cn(historyButton, 'participant-outcomes-trigger')} disabled={!participantId}
        onClick={() => void load()} type="button">Ver histórico</button>}
    {open && <CourseDialog busy={busy} onClose={() => setOpen(false)} title={participantName ? `Histórico de ${participantName}` : 'Atividades e certificados'}>
      {busy && <LoadingState compact>Carregando resultados...</LoadingState>}
      {error && <div role="alert"><p>{error}</p><button className={classicButton({ variant: 'secondary' })} onClick={() => void load()} type="button">Tentar novamente</button></div>}
      {data && <>
        <p>{data.completedActivities} {data.completedActivities === 1 ? 'atividade concluída' : 'atividades concluídas'} · {data.skippedActivities} {data.skippedActivities === 1 ? 'pulada' : 'puladas'}</p>
        <p className="leading-[1.6] text-muted-foreground">Jogos são opcionais e não alteram a elegibilidade do certificado.</p>
        <h3>Certificados emitidos</h3>
        {!data.certificates.length && <p>Nenhum certificado emitido. A conclusão dos dias continua no acompanhamento dos colaboradores.</p>}
        {data.certificates.map(certificate => <article className="m-0 min-w-0 rounded-lg bg-transparent p-0 shadow-card" key={certificate.id}>
          <strong>{certificate.eventTitle}</strong>
          <p>Emitido em {brasiliaDay(certificate.issuedAt)}{certificate.isDemonstration ? ' · Demonstrativo' : ''}</p>
          <a className={classicButton({ variant: 'secondary' })} href={certificateCompanyId
            ? `/api/platform/companies/${certificateCompanyId}/learning/certificates/${certificate.id}/pdf`
            : `/api/learning/certificates/${certificate.id}/pdf`}>Baixar certificado PDF</a>
        </article>)}
      </>}
    </CourseDialog>}
  </>;
}
import LoadingState from './LoadingState';
import { getErrorMessage } from '@/lib/errorMessage';
