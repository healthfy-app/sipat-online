import { CalendarDays, CalendarPlus, Gift } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { ApiError, listDrawTrainings, type DrawTraining } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import LoadingState from '@/LoadingState';
import { cn } from '@/lib/utils';
import { periodLabel } from '@/trainings/trainingFormat';
import { cascade } from '@/ui/motion';
import DrawRecordView from './DrawRecordView';
import DrawRow from './DrawRow';
import DrawRun from './DrawRun';
import DrawSetup from './DrawSetup';
import DrawTelao from './DrawTelao';
import { failureText } from './drawWords';

type View = { kind: 'list' } | { kind: 'setup'; training: DrawTraining } | { kind: 'draw'; id: string } | { kind: 'record'; id: string };

/** How often the list looks at the clock: the "em 6 min" goes down, and a draw whose hour came is read again. */
const TICK = 15_000;

/**
 * The prize draw at the end of each training, for who runs the company (or units of it, or the operation inside it):
 * each training with its draws, the rules of a new one, and the draw itself, round by round, until it is published.
 */
export default function DrawPage() {
  const [trainings, setTrainings] = useState<DrawTraining[] | null>(null);
  const [problem, setProblem] = useState<{ off: boolean; text: string } | null>(null);
  const [view, setView] = useState<View>({ kind: 'list' });
  const [show, setShow] = useState<string | null>(null);
  const [now, setNow] = useState(() => Date.now());
  // the training's board, in Conteúdos, where its draws are set on the days (for the company and for the operation inside it)
  const { pathname } = useLocation();
  const boardOf = (id: string) => `${pathname.replace(/\/sorteio$/, '/treinamentos')}/${id}`;

  const load = useCallback(() => {
    listDrawTrainings().then(setTrainings, failure => setProblem({
      off: failure instanceof ApiError && failure.code === 'draw.off',
      text: failureText(failure, 'Não foi possível abrir o sorteio.'),
    }));
  }, []);
  useEffect(load, [load]);
  // a draw set ahead comes out at its hour (the platform looks every 20 s): read the list again once it is due
  const due = trainings?.some(training => training.draws.some(draw => draw.status === 'Scheduled' && draw.scheduledAt
    && new Date(draw.scheduledAt).getTime() <= now)) ?? false;
  useEffect(() => {
    if (view.kind !== 'list') return undefined;
    const timer = window.setInterval(() => setNow(Date.now()), TICK);
    return () => window.clearInterval(timer);
  }, [view.kind]);
  useEffect(() => { if (due) load(); }, [due, now, load]);
  const back = () => { setView({ kind: 'list' }); load(); };

  if (problem) return <Page>
    <PageHeader title="Sorteio de encerramento" />
    <EmptyState description={problem.text} title={problem.off ? 'O sorteio não está ligado nesta empresa' : 'Algo deu errado'} />
  </Page>;
  if (!trainings) return <LoadingState>Carregando o sorteio...</LoadingState>;
  if (view.kind === 'setup') return <DrawSetup onBack={back} onStarted={id => setView({ kind: 'draw', id })} training={view.training} />;
  if (view.kind === 'draw') return <DrawRun id={view.id} onBack={back} onRecord={() => setView({ kind: 'record', id: view.id })} />;
  if (view.kind === 'record') return <DrawRecordView id={view.id} onBack={() => setView({ kind: 'draw', id: view.id })} />;

  return <Page>
    {show && <DrawTelao id={show} onClose={() => { setShow(null); load(); }} />}
    <PageHeader description="Programe os sorteios nos dias do treinamento, em Conteúdos: na hora marcada (horário de Brasília), a plataforma sorteia sozinha e publica. Abra no telão para mostrar." title="Sorteios" />
    {trainings.length === 0
      ? <EmptyState description="Quando houver um treinamento publicado, o sorteio dele aparece aqui." title="Nenhum treinamento para sortear" />
      : <ul className={cn('m-0 grid list-none gap-3 p-0', cascade)}>
        {trainings.map(training => {
          const draws = training.draws.filter(draw => draw.status !== 'Cancelled');
          const running = draws.find(draw => draw.status === 'Running' && !draw.scheduledAt);
          const ended = new Date(training.endsAt).getTime() < now;
          return <li className="grid gap-3 rounded-lg bg-card p-4 shadow-card" key={training.id}>
            <div className="flex flex-wrap items-start justify-between gap-3">
              <div className="grid min-w-0 gap-1">
                <strong className="text-[0.9375rem] leading-snug">{training.title}</strong>
                <span className="inline-flex flex-wrap items-center gap-1.5 text-sm text-muted-foreground tabular-nums">
                  <CalendarDays aria-hidden="true" className="size-4" />{periodLabel(training.startsAt, training.endsAt)}
                  {ended && <Badge variant="neutral">Encerrado</Badge>}
                </span>
              </div>
              <div className="flex flex-wrap gap-2">
                <Button asChild variant="ghost"><Link to={boardOf(training.id)}><CalendarPlus aria-hidden="true" />Programar sorteio</Link></Button>
                {/* a draw going on is finished first, on its own line */}
                {!running && <Button onClick={() => setView({ kind: 'setup', training })} variant="outline"><Gift aria-hidden="true" />Sorteio avulso</Button>}
              </div>
            </div>
            {draws.length > 0
              ? <ul className="m-0 grid list-none gap-2 p-0">
                {draws.map(draw => <DrawRow draw={draw} key={draw.id} now={now} onOpen={() => setView({ kind: 'draw', id: draw.id })} onShow={() => setShow(draw.id)} />)}
              </ul>
              : <p className="m-0 rounded-md border border-dashed border-border px-3 py-2.5 text-sm text-muted-foreground">
                Nenhum sorteio ainda. Programe um nos dias do treinamento ou faça um sorteio avulso agora.
              </p>}
          </li>;
        })}
      </ul>}
  </Page>;
}
