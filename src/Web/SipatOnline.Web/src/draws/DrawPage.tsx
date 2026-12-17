import { CalendarDays, Gift, Play, Trophy } from 'lucide-react';
import { useCallback, useEffect, useState } from 'react';
import { ApiError, listDrawTrainings, type DrawTraining } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { EmptyState, Page, PageHeader } from '@/components/ui/page';
import LoadingState from '@/LoadingState';
import DrawRecordView from './DrawRecordView';
import DrawRun from './DrawRun';
import DrawSetup from './DrawSetup';
import { day, failureText, plural } from './drawWords';

type View = { kind: 'list' } | { kind: 'setup'; training: DrawTraining } | { kind: 'draw'; id: string } | { kind: 'record'; id: string };

/**
 * The prize draw at the end of each training, for who runs the company (or units of it, or the operation inside it):
 * each training with its draws, the rules of a new one, and the draw itself, round by round, until it is published.
 */
export default function DrawPage() {
  const [trainings, setTrainings] = useState<DrawTraining[] | null>(null);
  const [problem, setProblem] = useState<{ off: boolean; text: string } | null>(null);
  const [view, setView] = useState<View>({ kind: 'list' });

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
    <PageHeader description="No fim de cada treinamento, sorteie prêmios entre quem participou: na empresa inteira ou em cada unidade." title="Sorteio de encerramento" />
    {trainings.length === 0
      ? <EmptyState description="Quando houver um treinamento publicado, o sorteio dele aparece aqui." title="Nenhum treinamento para sortear" />
      : <ul className="m-0 grid list-none gap-3 p-0">
        {trainings.map(training => {
          const running = training.draws.find(draw => draw.status === 'Running');
          const published = training.draws.filter(draw => draw.status === 'Published');
          const ended = new Date(training.endsAt).getTime() < Date.now();
          return <li className="grid gap-3 rounded-lg bg-card p-4 shadow-card sm:grid-cols-[1fr_auto] sm:items-center" key={training.id}>
            <div className="grid min-w-0 gap-1.5">
              <strong className="text-[0.9375rem] leading-snug">{training.title}</strong>
              <span className="inline-flex items-center gap-1.5 text-sm text-muted-foreground">
                <CalendarDays aria-hidden="true" className="size-4" />{day(training.startsAt)} a {day(training.endsAt)}
                {ended && <Badge variant="neutral">Encerrado</Badge>}
              </span>
              {training.draws.filter(draw => draw.status !== 'Cancelled').map(draw => <span className="inline-flex flex-wrap items-center gap-1.5 text-sm" key={draw.id}>
                {draw.status === 'Published' ? <Badge variant="success"><Trophy aria-hidden="true" className="size-3" />Publicado</Badge> : <Badge variant="warning">Em andamento</Badge>}
                <span className="text-muted-foreground">{draw.mode === 'Unit' ? draw.unitNames.join(', ') : 'Empresa inteira'} · {plural(draw.people, 'pessoa na urna', 'pessoas na urna')}</span>
              </span>)}
            </div>
            <div className="flex flex-wrap gap-2 sm:justify-end">
              {published.map(draw => <Button key={draw.id} onClick={() => setView({ kind: 'draw', id: draw.id })} variant="outline"><Trophy aria-hidden="true" />Ver ganhadores</Button>)}
              {running
                ? <Button className="bg-signal text-[#0b241f] hover:bg-signal/90" onClick={() => setView({ kind: 'draw', id: running.id })}><Play aria-hidden="true" />Continuar o sorteio</Button>
                : <Button onClick={() => setView({ kind: 'setup', training })} variant={published.length ? 'outline' : 'default'}>
                  <Gift aria-hidden="true" />{published.length ? 'Novo sorteio' : 'Preparar o sorteio'}
                </Button>}
            </div>
          </li>;
        })}
      </ul>}
  </Page>;
}
