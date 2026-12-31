import { CalendarDays, LayoutGrid, Plus } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { ApiError, getDraw, listDrawTrainings, type Draw, type DrawTraining } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import { ErrorNote } from '@/components/ui/note';
import { useLoaded } from '@/lib/useLoaded';
import LoadingState from '@/components/LoadingState';
import { cn } from '@/lib/utils';
import { trainingEnded } from '@/access/dates';
import { useDrill } from '@/drill/useDrill';
import { periodLabel } from '@/trainings/trainingFormat';
import { cascade } from '@/ui/motion';
import DrawRecordView from './DrawRecordView';
import DrawRow from './DrawRow';
import DrawRun from './run/DrawRun';
import DrawEditor from './editor/DrawEditor';
import DrawTelao from './stage/DrawTelao';
import UrnDrill from './urn/UrnDrill';
import { urnStep } from './urn/urnSteps';
import { getErrorMessage } from '@/lib/errorMessage';

type View = { kind: 'list' } | { kind: 'draw'; id: string } | { kind: 'record'; id: string };

/** How often the list looks at the clock: the "em 6 min" goes down, and a draw whose hour came is read again. */
const TICK = 15_000;

const sayUnread = (failure: unknown) => getErrorMessage(failure, 'Não foi possível abrir o sorteio.');

/**
 * The prize draw at the end of each training, for who runs the company (or units of it, or the operation inside it):
 * each training with its draws, the rules of a new one, and the draw itself, round by round, until it is published.
 */
export default function DrawPage() {
  // the company has the draw turned off: said in the place of the list
  const [off, setOff] = useState(false);
  const read = useCallback(() => listDrawTrainings().then(
    list => { setOff(false); return list; },
    failure => { setOff(failure instanceof ApiError && failure.code === 'draw.off'); throw failure; }), []);
  // a reading that fails keeps the list on the screen, and the next one that works takes the notice away
  const { answer: trainings, down, load } = useLoaded<DrawTraining[]>(read, sayUnread);
  const [view, setView] = useState<View>({ kind: 'list' });
  const drill = useDrill();
  const panel = <UrnDrill drill={drill} />;
  const [show, setShow] = useState<string | null>(null);
  // the steps of a draw, new or one that waits; while the one to change is read, its button waits
  const [editor, setEditor] = useState<{ training: DrawTraining; draw: Draw | null; ended: boolean } | null>(null);
  const [opening, setOpening] = useState<{ id: string; failure: string } | null>(null);
  const [now, setNow] = useState(() => Date.now());
  // the training's board, in Conteúdos, where its draws are set on the days (for the company and for the operation inside it)
  const { pathname } = useLocation();
  const boardOf = (id: string) => `${pathname.replace(/\/sorteio$/, '/treinamentos')}/${id}`;

  // a draw set ahead comes out at its hour (the platform looks every 20 s): read the list again once it is due
  const due = trainings?.some(training => training.draws.some(draw => draw.status === 'Scheduled' && draw.scheduledAt
    && new Date(draw.scheduledAt).getTime() <= now)) ?? false;
  useEffect(() => {
    if (view.kind !== 'list') return undefined;
    const timer = window.setInterval(() => setNow(Date.now()), TICK);
    return () => window.clearInterval(timer);
  }, [view.kind]);
  useEffect(() => { if (due) void load(); }, [due, now, load]);
  const back = () => { setView({ kind: 'list' }); void load(); };
  const edit = (training: DrawTraining, id: string) => {
    setOpening({ id, failure: '' });
    getDraw(id).then(draw => { setOpening(null); setEditor({ training, draw, ended: false }); },
      failure => setOpening({ id: '', failure: getErrorMessage(failure, 'Não foi possível abrir o sorteio.') }));
  };

  if (off || (!trainings && down)) return <Page>
    <PageHeader title="Sorteio de encerramento" />
    <EmptyState action={off ? undefined : <Button onClick={() => void load()} variant="outline">Tentar de novo</Button>} description={down}
      title={off ? 'O sorteio não está ligado nesta empresa' : 'Algo deu errado'} />
  </Page>;
  if (!trainings) return <LoadingState>Carregando o sorteio...</LoadingState>;
  if (view.kind === 'draw') return <>{panel}<DrawRun drill={drill} id={view.id} onBack={back} onRecord={() => setView({ kind: 'record', id: view.id })} /></>;
  if (view.kind === 'record') return <>{panel}<DrawRecordView drill={drill} id={view.id} onBack={() => setView({ kind: 'draw', id: view.id })} /></>;

  return <Page>
    {panel}
    {show && <DrawTelao id={show} onClose={() => { setShow(null); void load(); }} />}
    {editor && <DrawEditor draw={editor.draw} live onChanged={() => { setEditor(null); void load(); }} onClose={() => setEditor(null)}
      onStarted={id => { setEditor(null); setView({ kind: 'draw', id }); }} preferLive={editor.ended} training={editor.training} />}
    <PageHeader description="Crie um ou vários sorteios em cada treinamento. Na hora marcada (horário de Brasília), a plataforma sorteia sozinha e todos veem o cronômetro e os ganhadores no mesmo instante." title="Sorteios" />
    <ErrorNote retry={load}>{down}</ErrorNote>
    {opening?.failure && <p className="m-0 text-sm font-medium text-destructive" role="alert">{opening.failure}</p>}
    {trainings.length === 0
      ? <EmptyState description="Quando houver um treinamento publicado, os sorteios dele aparecem aqui." title="Nenhum treinamento para sortear" />
      : <ul className={cn('m-0 grid list-none gap-4 p-0', cascade)}>
        {trainings.map(training => {
          const draws = training.draws.filter(draw => draw.status !== 'Cancelled');
          const ended = trainingEnded(training.endsAt, new Date(now));
          return <li className="grid gap-4 rounded-xl bg-card p-5 shadow-card max-sm:p-4" key={training.id}>
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div className="grid min-w-0 gap-1">
                <strong className="text-base leading-snug" data-no-translate>{training.title}</strong>
                <span className="inline-flex flex-wrap items-center gap-1.5 text-sm text-muted-foreground tabular-nums">
                  <CalendarDays aria-hidden="true" className="size-4" />{periodLabel(training.startsAt, training.endsAt)}
                  {ended && <Badge variant="neutral">Encerrado</Badge>}
                </span>
              </div>
              <div className="flex flex-wrap gap-2">
                <Button asChild variant="ghost"><Link title="Abrir o treinamento em Conteúdos e arrastar os sorteios para os dias" to={boardOf(training.id)}><LayoutGrid aria-hidden="true" />Montar por dia</Link></Button>
                <Button onClick={() => setEditor({ training, draw: null, ended })}><Plus aria-hidden="true" />Novo sorteio</Button>
              </div>
            </div>
            {draws.length > 0
              ? <ul className="m-0 grid list-none p-0">
                {draws.map(draw => <DrawRow board={boardOf(training.id)} busy={opening?.id === draw.id} draw={draw} key={draw.id} now={now}
                  onEdit={() => edit(training, draw.id)} onOpen={() => setView({ kind: 'draw', id: draw.id })} onShow={() => setShow(draw.id)} onUrn={() => drill.open(urnStep(draw.id))} />)}
              </ul>
              : <p className="m-0 rounded-lg border border-dashed border-border px-4 py-3 text-sm text-muted-foreground">
                Nenhum sorteio neste treinamento ainda. Crie o primeiro: ele pode ir para um dia agora ou depois.
              </p>}
          </li>;
        })}
      </ul>}
  </Page>;
}
