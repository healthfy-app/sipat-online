import { CalendarClock, CalendarDays, Gift, MonitorPlay, Play, Trophy } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { ApiError, listDrawTrainings, type DrawTraining } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import LoadingState from '@/LoadingState';
import DrawRecordView from './DrawRecordView';
import DrawRun from './DrawRun';
import DrawSetup from './DrawSetup';
import DrawShow from './DrawShow';
import { day, failureText, plural } from './drawWords';

type View = { kind: 'list' } | { kind: 'setup'; training: DrawTraining } | { kind: 'draw'; id: string } | { kind: 'record'; id: string };

const moment = (value: string) => new Date(value).toLocaleString('pt-BR', { weekday: 'short', day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' });

/**
 * The prize draw at the end of each training, for who runs the company (or units of it, or the operation inside it):
 * each training with its draws, the rules of a new one, and the draw itself, round by round, until it is published.
 */
export default function DrawPage() {
  const [trainings, setTrainings] = useState<DrawTraining[] | null>(null);
  const [problem, setProblem] = useState<{ off: boolean; text: string } | null>(null);
  const [view, setView] = useState<View>({ kind: 'list' });
  const [show, setShow] = useState<string | null>(null);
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
    {show && <DrawShow id={show} onClose={() => { setShow(null); load(); }} />}
    <PageHeader description="Programe os sorteios nos dias do treinamento, em Conteúdos: na hora marcada, a plataforma sorteia sozinha e publica. Abra no telão para mostrar." title="Sorteios" />
    {trainings.length === 0
      ? <EmptyState description="Quando houver um treinamento publicado, o sorteio dele aparece aqui." title="Nenhum treinamento para sortear" />
      : <ul className="m-0 grid list-none gap-3 p-0">
        {trainings.map(training => {
          const running = training.draws.find(draw => draw.status === 'Running' && !draw.scheduledAt);
          const published = training.draws.filter(draw => draw.status === 'Published');
          const ended = new Date(training.endsAt).getTime() < Date.now();
          return <li className="grid gap-3 rounded-lg bg-card p-4 shadow-card sm:grid-cols-[1fr_auto] sm:items-center" key={training.id}>
            <div className="grid min-w-0 gap-1.5">
              <strong className="text-[0.9375rem] leading-snug">{training.title}</strong>
              <span className="inline-flex items-center gap-1.5 text-sm text-muted-foreground">
                <CalendarDays aria-hidden="true" className="size-4" />{day(training.startsAt)} a {day(training.endsAt)}
                {ended && <Badge variant="neutral">Encerrado</Badge>}
              </span>
              {training.draws.filter(draw => draw.status !== 'Cancelled').map(draw => <span className="flex flex-wrap items-center gap-1.5 text-sm" key={draw.id}>
                {draw.status === 'Published' ? <Badge variant="success"><Trophy aria-hidden="true" className="size-3" />Publicado</Badge>
                  : draw.status === 'Scheduled' ? <Badge variant="warning"><CalendarClock aria-hidden="true" className="size-3" />Programado</Badge>
                    : <Badge variant="warning">Em andamento</Badge>}
                {draw.name && <strong className="font-semibold">{draw.name}</strong>}
                <span className="text-muted-foreground">
                  {[draw.dayNumber ? `Dia ${draw.dayNumber}` : null, draw.scheduledAt ? moment(draw.scheduledAt) : null,
                    draw.status === 'Scheduled' ? (draw.prizes ? plural(draw.prizes, 'prêmio', 'prêmios') : null) : plural(draw.people, 'pessoa na urna', 'pessoas na urna'),
                    draw.mode === 'Unit' ? draw.unitNames.join(', ') : null].filter(Boolean).join(' · ')}
                </span>
                {draw.status !== 'Running' && <Button className="h-7 px-2" onClick={() => setShow(draw.id)} size="sm" variant="ghost"><MonitorPlay aria-hidden="true" />Telão</Button>}
              </span>)}
              {!training.draws.some(draw => draw.status === 'Scheduled') && <Link className="text-sm font-medium text-primary underline-offset-4 hover:underline" to={boardOf(training.id)}>Programar sorteio nos dias</Link>}
            </div>
            <div className="flex flex-wrap gap-2 sm:justify-end">
              {published.map(draw => <Button key={draw.id} onClick={() => setView({ kind: 'draw', id: draw.id })} variant="outline"><Trophy aria-hidden="true" />Ver ganhadores</Button>)}
              {running
                ? <Button className="bg-signal text-[#0b241f] hover:bg-signal/90" onClick={() => setView({ kind: 'draw', id: running.id })}><Play aria-hidden="true" />Continuar o sorteio</Button>
                : <Button onClick={() => setView({ kind: 'setup', training })} variant="outline">
                  <Gift aria-hidden="true" />Sorteio avulso
                </Button>}
            </div>
          </li>;
        })}
      </ul>}
  </Page>;
}
