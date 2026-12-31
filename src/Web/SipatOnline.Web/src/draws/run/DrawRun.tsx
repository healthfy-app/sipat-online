import { ArrowLeft, Send } from 'lucide-react';
import { cancelDraw, publishDraw, skipDrawRound } from '@/api';
import { Button } from '@/components/ui/button';
import { Page } from '@/components/ui/page';
import { ErrorNote } from '@/components/ui/note';
import LoadingState from '@/components/LoadingState';
import { personStep } from '@/collaborators/person/personStep';
import type { Drill } from '@/drill/useDrill';
import { urnStep } from '../urn/urnSteps';
import { DrawRounds } from './DrawRounds';
import { DrawRunHeader } from './DrawRunHeader';
import { DrawRunStage } from './DrawRunStage';
import { useDrawRun } from './useDrawRun';

/** The draw itself: the round of the moment on a stage, each winner drawn on the server, then the whole result to publish. */
export default function DrawRun({ id, drill, onBack, onRecord }: { id: string; drill: Drill; onBack: () => void; onRecord: () => void }) {
  const { draw, load, state, rolling, shown, setShown, act, pick } = useDrawRun(id);
  const back = <Button className="justify-self-start" onClick={onBack} size="sm" variant="ghost"><ArrowLeft aria-hidden="true" />Todos os treinamentos</Button>;
  if (!draw) return state.failure ? <Page>{back}<ErrorNote retry={load}>{state.failure}</ErrorNote></Page> : <LoadingState>Abrindo o sorteio...</LoadingState>;

  const current = draw.currentRound === null ? null : draw.rounds.find(round => round.index === draw.currentRound) ?? null;
  const last = shown === null ? null : draw.rounds.find(round => round.index === shown) ?? null;
  const stage = last ?? current;
  const running = draw.status === 'Running';

  return <Page>
    {back}
    <DrawRunHeader draw={draw} onRecord={onRecord} onUrn={() => drill.open(urnStep(id))} />

    {running && stage && <DrawRunStage busy={state.busy} current={current} draw={draw} onNext={() => setShown(null)} onPick={(round, absent) => void pick(round, absent)}
      onSkip={round => void act(() => skipDrawRound(draw.id, round))} onUrn={round => drill.open(urnStep(id, round))} rolling={rolling} shownLast={last} stage={stage} />}

    {running && !current && !rolling && <div className="flex flex-wrap items-center gap-3 rounded-lg border border-signal/60 bg-signal/10 p-4">
      <p className="m-0 flex-1 text-sm"><strong>Todas as rodadas terminaram.</strong> Publique para que cada participante veja os ganhadores da sua urna.</p>
      <Button disabled={state.busy} onClick={() => void act(() => publishDraw(draw.id))}><Send aria-hidden="true" />Publicar para os participantes</Button>
    </div>}

    <DrawRounds draw={draw} onPerson={personId => drill.open(personStep(personId))} rollingRound={rolling ? shown : null} running={running} />

    {running && <Button className="justify-self-start" disabled={state.busy} onClick={() => { if (window.confirm('Cancelar este sorteio? Ele fica no registro como cancelado e outro pode ser feito.')) void act(() => cancelDraw(draw.id)).then(done => done && onBack()); }} variant="destructive">
      Cancelar o sorteio
    </Button>}
    {state.failure && <p className="m-0 text-sm font-medium text-destructive" role="alert">{state.failure}</p>}
  </Page>;
}
