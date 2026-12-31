import { Award, Download } from 'lucide-react';
import { useCallback, useMemo } from 'react';
import { certificatePdfUrl, getLearningParticipantReport, getParticipantOutcomes, onPartnerAddress, type ParticipantOutcomes } from '@/api';
import { downloadCsv } from '@/collaborators/sheet/csvFile';
import { participantReportCsv, reportFileName } from '@/collaborators/participantReports';
import { Badge } from '@/components/ui/badge';
import { Button, buttonVariants } from '@/components/ui/button';
import { formatDuration } from '@/dashboard/companyDashboardData';
import { Arriving } from '@/drill/Arriving';
import { useWhose } from '@/drill/whose';
import { brasiliaDay, whole } from '@/lib/format';
import { useLoaded } from '@/lib/useLoaded';
import { dayToShow, personTrainings, totalsOf, type PersonTotals } from './personDays';
import { GameLine, PersonDayRow } from './PersonDayRow';
import { loginLine } from './personStep';

function Totals({ totals }: { totals: PersonTotals }) {
  const each: [label: string, value: string][] = [
    ['Dias concluídos', `${totals.daysDone} de ${totals.days}`],
    ['Vídeos concluídos', `${totals.videosDone} de ${totals.videos}`],
    ['Tempo assistido', formatDuration(totals.watchedMilliseconds)],
    ['Jogos concluídos', whole(totals.games)],
  ];
  return (
    <dl className="m-0 grid grid-cols-4 gap-x-4 gap-y-3 max-sm:grid-cols-2">
      {each.map(([label, value]) => <div className="grid gap-0.5" key={label}>
        <dt className="text-xs text-muted-foreground">{label}</dt>
        <dd className="m-0 text-lg font-semibold tracking-tight tabular-nums">{value}</dd>
      </div>)}
    </dl>
  );
}

const heading = 'm-0 text-sm font-semibold';

function Certificates({ certificates, companyId }: { certificates: ParticipantOutcomes['certificates']; companyId?: string }) {
  return (
    <section aria-label="Certificados" className="grid gap-1">
      <h3 className={heading}>Certificados</h3>
      {certificates.length === 0 && <p className="m-0 text-sm text-muted-foreground">Nenhum certificado emitido.</p>}
      <ul className="m-0 grid list-none gap-0 p-0 text-sm">
        {certificates.map(certificate => <li className="flex flex-wrap items-center gap-x-3 gap-y-1 py-1.5" key={certificate.id}>
          <Award aria-hidden="true" className="size-4 shrink-0 text-primary" />
          <span className="min-w-0 flex-1 [overflow-wrap:anywhere]" data-no-translate>{certificate.eventTitle}</span>
          {certificate.isDemonstration && <Badge variant="neutral">Demonstrativo</Badge>}
          <span className="text-xs text-muted-foreground tabular-nums">Emitido em {brasiliaDay(certificate.issuedAt)}</span>
          {/* a partner's address has the ZIP of every certificate, and no route to the file of one */}
          {!onPartnerAddress() && <a aria-label={`Ver o certificado de ${certificate.eventTitle}`} className={buttonVariants({ variant: 'ghost', size: 'sm' })}
            href={certificatePdfUrl(certificate.id, true, companyId)} rel="noopener noreferrer" target="_blank">Ver PDF</a>}
        </li>)}
      </ul>
    </section>
  );
}

/** One person to the last video: the days of each training with what they made of them, the games and the certificates. */
export default function PersonDetail({ id, trainingId, companyId }: { id: string; trainingId: string | null; companyId?: string }) {
  const { answer, down, load } = useLoaded(useCallback(
    async () => {
      const [report, outcomes] = await Promise.all([getLearningParticipantReport(id, companyId), getParticipantOutcomes(id, companyId)]);
      return { report, outcomes };
    }, [id, companyId]));
  useWhose(answer?.report.displayName, answer ? loginLine(answer.report.loginIdentifier) : undefined);
  const shown = useMemo(() => {
    if (!answer) return null;
    const { trainings, loose } = personTrainings(answer.report, answer.outcomes.games, trainingId);
    return { trainings, loose, first: dayToShow(trainings), totals: totalsOf(trainings, loose) };
  }, [answer, trainingId]);
  if (!answer || !shown) return <Arriving down={down} load={load}>Carregando o andamento...</Arriving>;
  const { trainings, loose, first, totals } = shown;
  return (
    <div className="grid gap-6">
      {trainings.length > 0 ? <Totals totals={totals} /> : <p className="m-0 text-sm text-muted-foreground">{trainingId === null
        ? 'Este colaborador ainda não recebeu nenhum dia de treinamento.'
        : 'Este colaborador ainda não recebeu nenhum dia deste treinamento.'}</p>}
      {trainings.map(training => (
        <section aria-label={training.title ?? 'Outros vídeos'} className="grid gap-1" data-no-translate={training.title ? 'hints' : undefined} key={training.id}>
          <h3 className={heading} data-no-translate={training.title ? '' : undefined}>{training.title ?? 'Outros vídeos'}</h3>
          <ul className="m-0 list-none p-0">{training.days.map(day => <PersonDayRow day={day} key={day.id} startOpen={day.id === first} />)}</ul>
        </section>
      ))}
      {loose.length > 0 && <section aria-label="Jogos de outros dias" className="grid gap-1">
        <h3 className={heading}>Jogos de outros dias</h3>
        <ul className="m-0 grid list-none gap-0 p-0 text-sm">{loose.map(game => <GameLine game={game} key={`${game.recordedAt}-${game.title}`} />)}</ul>
      </section>}
      <Certificates certificates={answer.outcomes.certificates} companyId={companyId} />
      <Button className="justify-self-start" onClick={() => downloadCsv(reportFileName(answer.report.displayName), participantReportCsv(answer.report))} size="sm" variant="outline">
        <Download aria-hidden="true" />Baixar relatório (CSV)
      </Button>
    </div>
  );
}
