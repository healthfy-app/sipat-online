import { ArrowLeft, FileText, Gift, Send, ShieldCheck, ShieldAlert, Trophy, UserX } from 'lucide-react';
import { useReducedMotion } from 'motion/react';
import { useCallback, useEffect, useState } from 'react';
import { cancelDraw, getDraw, pickDrawWinner, publishDraw, skipDrawRound, type Draw, type DrawRound } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Page, PageHeader } from '@/components/ui/page';
import LoadingState from '@/LoadingState';
import { cn } from '@/lib/utils';
import PrizePhoto from './PrizePhoto';
import { chancesLabel, prizeLabel, ruleLabel } from './drawWords';
import { plural } from '@/lib/format';
import { getErrorMessage } from '@/lib/errorMessage';

const SUSPENSE_MS = 1800;
const where = (round: DrawRound) => round.unitName ?? 'Empresa inteira';

function Winner({ round, big = false }: { round: DrawRound; big?: boolean }) {
  if (round.skipped) return <span className="text-sm text-muted-foreground">Rodada pulada: ninguém mais na urna.</span>;
  if (!round.winner) return <span className="text-sm text-muted-foreground">Aguardando o sorteio</span>;
  const details = [round.winner.unitName, round.winner.sectorName].filter(Boolean).join(' · ');
  return <span className="grid gap-0.5">
    <strong className={cn('leading-tight', big ? 'text-2xl text-white sm:text-3xl' : 'text-[0.9375rem]')} data-no-translate>{round.winner.name}</strong>
    {details && <span className={cn('text-sm', big ? 'text-white/70' : 'text-muted-foreground')} data-no-translate>{details}</span>}
    {round.absent.length > 0 && <span className={cn('text-xs', big ? 'text-white/60' : 'text-muted-foreground')}>Não estava presente: <span data-no-translate>{round.absent.join(', ')}</span></span>}
  </span>;
}

/** The draw itself: the round of the moment on a stage, each winner drawn on the server, then the whole result to publish. */
export default function DrawRun({ id, onBack, onRecord }: { id: string; onBack: () => void; onRecord: () => void }) {
  const reduced = useReducedMotion();
  const [draw, setDraw] = useState<Draw | null>(null);
  const [rolling, setRolling] = useState(false);
  const [shown, setShown] = useState<number | null>(null);
  const [state, setState] = useState<{ busy: boolean; failure: string }>({ busy: false, failure: '' });

  const load = useCallback(() => { getDraw(id).then(setDraw, failure => setState({ busy: false, failure: getErrorMessage(failure, 'Não foi possível abrir o sorteio.') })); }, [id]);
  useEffect(load, [load]);
  if (!draw) return state.failure ? <Page><p className="m-0 text-sm font-medium text-destructive" role="alert">{state.failure}</p></Page> : <LoadingState>Abrindo o sorteio...</LoadingState>;

  // true when it went through; a refusal is said and the draw is read again
  const act = async (action: () => Promise<unknown>): Promise<boolean> => {
    setState({ busy: true, failure: '' });
    try {
      const next = await action();
      if (next && typeof next === 'object' && 'rounds' in next) setDraw(next as Draw);
      setState({ busy: false, failure: '' });
      return true;
    } catch (failure) { setState({ busy: false, failure: getErrorMessage(failure, 'Não foi possível concluir.') }); load(); return false; }
  };
  const pick = async (round: number, absent?: string) => {
    setRolling(true); setShown(round);
    const started = Date.now();
    const done = await act(() => pickDrawWinner(draw.id, round, absent));
    const wait = done && !reduced ? Math.max(0, SUSPENSE_MS - (Date.now() - started)) : 0;
    window.setTimeout(() => setRolling(false), wait);
  };

  const current = draw.currentRound === null ? null : draw.rounds.find(round => round.index === draw.currentRound) ?? null;
  const last = shown === null ? null : draw.rounds.find(round => round.index === shown) ?? null;
  const stage = last ?? current;
  const groups = [...new Set(draw.rounds.map(where))].map(name => ({ name, rounds: draw.rounds.filter(round => where(round) === name) }));
  const running = draw.status === 'Running';
  // the round being drawn keeps its secret on the list until the stage shows it
  const hidden = (round: DrawRound) => rolling && round.index === shown;
  const photoOf = (prize: number) => draw.prizeList.find(item => item.prize === prize)?.photo ?? null;

  return <Page>
    <Button className="justify-self-start" onClick={onBack} size="sm" variant="ghost"><ArrowLeft aria-hidden="true" />Todos os treinamentos</Button>
    <PageHeader
      badge={draw.status === 'Published' ? <Badge variant="success">Publicado</Badge> : draw.status === 'Cancelled' ? <Badge variant="neutral">Cancelado</Badge> : <Badge variant="warning">Em andamento</Badge>}
      description={`${ruleLabel(draw.rule)} · ${chancesLabel(draw.chances)} · ${plural(draw.people, 'pessoa', 'pessoas')} na urna`}
      eyebrow={draw.mode === 'Unit' ? 'Sorteio por unidade' : 'Sorteio da empresa'}
      title={<span data-no-translate>{draw.trainingTitle}</span>}
    />
    <div className="flex flex-wrap items-center gap-x-3 gap-y-2 rounded-lg border border-border bg-card px-4 py-2.5 text-sm">
      {draw.urnIntact ? <ShieldCheck aria-hidden="true" className="size-4 text-success" /> : <ShieldAlert aria-hidden="true" className="size-4 text-destructive" />}
      <span className="flex-1">Código da urna <strong className="font-mono tracking-wide">{draw.urnCode || '—'}</strong>
        <span className="text-muted-foreground">{draw.urnIntact ? ' · a urna é a mesma de quando o sorteio começou' : ' · a urna não confere com o código'}</span></span>
      <Button onClick={onRecord} size="sm" variant="outline"><FileText aria-hidden="true" />Ata do sorteio</Button>
    </div>

    {running && stage && <section aria-live="polite" className="grid justify-items-center gap-4 rounded-2xl bg-[radial-gradient(120%_90%_at_50%_0%,var(--color-sipat)_0%,var(--color-forest-deep)_70%)] px-5 py-8 text-center text-white">
      <span className="inline-flex items-center gap-2 rounded-full bg-white/10 px-3 py-1 text-xs font-semibold tracking-wide uppercase">
        <Gift aria-hidden="true" className="size-3.5 text-signal" /><span>{prizeLabel(stage.prize, stage.prizeName)} · <span data-no-translate={stage.unitName ? true : undefined}>{where(stage)}</span></span>
      </span>
      {photoOf(stage.prize) && <PrizePhoto alt={stage.prizeName ?? `${stage.prize}º prêmio`} className="size-32 rounded-2xl shadow-[0_18px_40px_-18px_rgb(0_0_0/80%)] ring-4 ring-white/15 sm:size-40" url={photoOf(stage.prize)} />}
      {rolling
        ? <div className="grid justify-items-center gap-3 py-2">
          <Trophy aria-hidden="true" className="size-14 animate-bounce text-signal motion-reduce:animate-none" />
          <strong className="text-xl">Sorteando...</strong>
        </div>
        : stage.winner
          ? <div className="grid justify-items-center gap-3 animate-rise-in motion-reduce:animate-none">
            <Trophy aria-hidden="true" className="size-12 text-signal" />
            <Winner big round={stage} />
          </div>
          : <div className="grid justify-items-center gap-1 py-2">
            <strong className="text-4xl tabular-nums">{stage.left.toLocaleString('pt-BR')}</strong>
            <span className="text-sm text-white/70">{stage.left === 1 ? 'pessoa na urna' : 'pessoas na urna'}{draw.chances === 'PerDay' && ` · ${plural(stage.leftChances, 'chance', 'chances')}`}</span>
          </div>}
      {!rolling && <div className="flex flex-wrap justify-center gap-2">
        {stage.winner && last?.index === stage.index && <Button className="border-white/30 bg-transparent text-white hover:bg-white/10" disabled={state.busy} onClick={() => void pick(stage.index, stage.winner?.personId)} variant="outline">
          <UserX aria-hidden="true" />Não está presente: sortear outra pessoa
        </Button>}
        {current && (stage.winner || stage.skipped) && <Button className="bg-signal text-forest-deep hover:bg-signal/90" onClick={() => setShown(null)}>Próximo prêmio</Button>}
        {current && !stage.winner && !stage.skipped && (current.left > 0
          ? <Button className="h-12 bg-signal px-8 text-base text-forest-deep hover:bg-signal/90" disabled={state.busy} onClick={() => void pick(current.index)}>Sortear</Button>
          : <Button className="bg-white text-forest-deep hover:bg-white/90" disabled={state.busy} onClick={() => void act(() => skipDrawRound(draw.id, current.index))}>Ninguém mais na urna: pular</Button>)}
      </div>}
    </section>}

    {running && !current && !rolling && <div className="flex flex-wrap items-center gap-3 rounded-lg border border-signal/60 bg-signal/10 p-4">
      <p className="m-0 flex-1 text-sm"><strong>Todas as rodadas terminaram.</strong> Publique para que cada participante veja os ganhadores da sua urna.</p>
      <Button disabled={state.busy} onClick={() => void act(() => publishDraw(draw.id))}><Send aria-hidden="true" />Publicar para os participantes</Button>
    </div>}

    <section className="grid gap-4">
      <h2 className="m-0 text-base font-semibold">{draw.status === 'Published' ? 'Ganhadores' : 'Rodadas'}</h2>
      {groups.map(group => <div className="grid gap-2" key={group.name}>
        {groups.length > 1 && <h3 className="m-0 text-sm font-semibold text-muted-foreground" data-no-translate={group.rounds[0].unitName ? true : undefined}>{group.name}</h3>}
        <ol className="m-0 grid list-none gap-2 p-0">
          {group.rounds.map(round => <li className={cn('flex items-center gap-3 rounded-lg bg-card p-3 shadow-card', round.index === draw.currentRound && running && 'ring-2 ring-signal')} key={round.index}>
            {photoOf(round.prize)
              ? <span className="relative shrink-0">
                <PrizePhoto alt={round.prizeName ?? `${round.prize}º prêmio`} className="size-12 rounded-lg" url={photoOf(round.prize)} />
                <span className={cn('absolute -top-1.5 -left-1.5 grid size-6 place-items-center rounded-full text-[0.6875rem] font-bold shadow', round.winner && !hidden(round) ? 'bg-signal text-forest-deep' : 'bg-card text-muted-foreground')}>{round.prize}º</span>
              </span>
              : <span className={cn('grid size-9 shrink-0 place-items-center rounded-full text-sm font-bold', round.winner && !hidden(round) ? 'bg-signal text-forest-deep' : 'bg-muted text-muted-foreground')}>{round.prize}º</span>}
            <span className="grid min-w-0 gap-0.5">
              {round.prizeName && <span className="text-xs font-semibold tracking-wide text-muted-foreground uppercase" data-no-translate>{round.prizeName}</span>}
              <Winner round={hidden(round) ? { ...round, winner: null, absent: [] } : round} />
            </span>
          </li>)}
        </ol>
      </div>)}
    </section>

    {running && <Button className="justify-self-start" disabled={state.busy} onClick={() => { if (window.confirm('Cancelar este sorteio? Ele fica no registro como cancelado e outro pode ser feito.')) void act(() => cancelDraw(draw.id)).then(done => done && onBack()); }} variant="destructive">
      Cancelar o sorteio
    </Button>}
    {state.failure && <p className="m-0 text-sm font-medium text-destructive" role="alert">{state.failure}</p>}
  </Page>;
}
