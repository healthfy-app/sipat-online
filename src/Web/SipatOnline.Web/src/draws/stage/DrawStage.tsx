import { useReducedMotion } from 'motion/react';
import { Ban, CalendarPlus, Gift, SearchX, Trophy, type LucideIcon } from 'lucide-react';
import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { getDrawLive, getMyDrawLive, type DrawLive } from '@/api';
import { Eyebrow } from '@/ranking/Stage';
import { DrawClockPill, DrawCountdown, DrawOrb } from './DrawCountdown';
import { DrawMine } from './DrawMine';
import { DrawPrizeRow } from './DrawPrizeRow';
import { DrawReveal } from './DrawReveal';
import { DrawWinners } from './DrawWinners';
import { useClocked, useDrawLive, useServerSecond, type DrawLink } from './drawClock';
import { momentAt, sameMoment, timeLeft } from './drawTimeline';
import { drawWhenLong } from '@/draws/drawWords';
import { plural } from '@/lib/format';

const label = 'text-[0.6875rem] font-bold tracking-[0.2em] text-white/55 uppercase sm:text-xs';

/** Something to say in place of the draw: it is not there, was cancelled, or nobody was in it. */
function Notice({ icon: Icon, title, line, children }: { icon: LucideIcon; title: string; line?: string; children?: ReactNode }) {
  return <div className="grid justify-items-center gap-3 py-6 text-center">
    <span aria-hidden="true" className="grid size-16 place-items-center rounded-3xl bg-white/[0.07] ring-1 ring-white/10 ring-inset"><Icon className="size-7 text-white/60" /></span>
    <strong className="font-display text-[clamp(1.5rem,5vw,2.25rem)] leading-tight font-bold text-balance text-white">{title}</strong>
    {line && <span className="max-w-md text-[0.9375rem] text-white/70 sm:text-base">{line}</span>}
    {children}
  </div>;
}

/** Before the result: the countdown to the hour by the server's clock, then the urn being drawn; with the prizes, and for a participant where they stand. */
function Waiting({ live, now, link, still, invite }: { live: DrawLive; now: () => number; link: DrawLink; still: boolean; invite?: ReactNode }) {
  const second = useServerSecond(now);
  const at = live.scheduledAt ? Date.parse(live.scheduledAt) : null;
  const left = at === null ? null : timeLeft(at, second);
  const byHand = live.status === 'Running' && at === null;
  const late = at !== null && second * 1000 - at > 45_000;
  return <>
    {left && left.total > 0
      ? <div className="grid justify-items-center gap-5 sm:gap-6">
        <span className={label}>{left.total <= 10 ? 'Prepare-se' : left.total <= 60 ? 'Falta pouco' : 'O sorteio começa em'}</span>
        <DrawCountdown left={left} still={still} />
        <DrawClockPill link={link} second={second} />
      </div>
      : at === null && !byHand
        ? <Notice icon={CalendarPlus} line="Em Conteúdos, arraste o sorteio para um dia do treinamento: ele passa a ter data e hora." title="Este sorteio ainda não está em um dia" />
        : <DrawOrb line={byHand ? 'Os ganhadores aparecem aqui assim que o sorteio for publicado.'
          : late ? 'Está demorando mais que o normal. Os ganhadores aparecem aqui assim que saírem.' : 'Os ganhadores aparecem em instantes, ao mesmo tempo para todos.'}
          title={byHand ? 'Sorteio ao vivo' : 'Sorteando agora'} />}
    {live.mine && <DrawMine live={live} mine={live.mine} />}
    <DrawPrizeRow prizes={live.prizeList} />
    {left && left.total > 0 && invite}
  </>;
}

/**
 * The result, shown by the server's clock from the moment it gave: a few seconds for every screen to learn of it, each
 * winner in turn, and then all of them. A screen that arrives in the middle is where the others are; one that arrives
 * after sees who won, and may see the show again.
 */
function Showing({ live, now, still, onResult }: { live: DrawLive; now: () => number; still: boolean; onResult?: (live: DrawLive) => void }) {
  const [replay, setReplay] = useState<number | null>(null);
  const anchor = replay ?? (live.revealAt ? Date.parse(live.revealAt) : 0);
  const count = live.winners.length;
  const read = useCallback((at: number) => momentAt(at - anchor, count), [anchor, count]);
  const moment = useClocked(now, read, sameMoment);
  // paper at the end only for who watched the show
  const [watched, setWatched] = useState(false);
  useEffect(() => { if (moment.kind === 'turn') setWatched(true); }, [moment.kind]);
  useEffect(() => { if (moment.kind === 'over') onResult?.(live); }, [moment.kind, live, onResult]);
  // the pictures are fetched while the screens wait, so no face arrives late in its turn
  useEffect(() => {
    for (const picture of [...live.winners.map(winner => winner.picture), ...live.faces.map(face => face.picture)]) if (picture) new Image().src = picture;
  }, [live.winners, live.faces]);

  if (count === 0) return <Notice icon={Trophy} line={`${plural(live.people, 'pessoa', 'pessoas')} na urna.`} title="Ninguém entrou na urna deste sorteio" />;
  if (moment.kind === 'before') return <DrawOrb line="Ao mesmo tempo em todas as telas." title={`Os ganhadores saem em ${Math.ceil(moment.left / 1000)}`} />;
  if (moment.kind === 'turn') return <DrawReveal key={moment.turn} live={live} step={moment.step} still={still} turn={moment.turn} />;
  return <DrawWinners celebrate={watched} live={live} onReplay={() => { setWatched(false); setReplay(now()); }} />;
}

/**
 * The screen of a draw, the same for everyone who opens it: the big screen of who manages it (`admin`) and each
 * participant's own (`learner`). Before the hour it counts down by the server's clock; at the hour the platform draws;
 * and the winners show at the same instant on every screen. `invite` is shown while it waits (the way in, on the big
 * screen); `onResult` is called once the winners are all on.
 */
export default function DrawStage({ id, source, invite, onResult, gone }: {
  id: string; source: 'admin' | 'learner'; invite?: ReactNode; onResult?: (live: DrawLive) => void;
  /** What to offer when the draw is not there for who looks. */
  gone?: ReactNode;
}) {
  const read = useCallback(() => (source === 'admin' ? getDrawLive(id) : getMyDrawLive(id)), [id, source]);
  const { live, now, link, missing } = useDrawLive(read);
  const still = useReducedMotion() ?? false;

  if (missing) return <div className="pt-10"><Notice icon={SearchX} line="Ele pode ter sido cancelado, ou é de outro treinamento ou de outra unidade." title="Este sorteio não está disponível">{gone}</Notice></div>;
  if (!live) return <p className="m-0 pt-24 text-center text-white/60" role="status">Abrindo o sorteio...</p>;

  const showing = live.status === 'Published';
  const when = live.scheduledAt ? `${live.dayNumber ? `Dia ${live.dayNumber} · ` : ''}${drawWhenLong(live.scheduledAt)}` : live.dayNumber ? `Dia ${live.dayNumber}` : null;
  return <div aria-live="polite" className="grid justify-items-center gap-8 pt-6 text-center sm:gap-10 sm:pt-10">
    <header className="grid max-w-full justify-items-center gap-3">
      <Eyebrow icon={Gift} named={!!live.trainingTitle}>{live.trainingTitle || 'Sorteio'}</Eyebrow>
      <h1 className="m-0 font-display text-[clamp(1.875rem,6vw,3.25rem)] leading-[1.05] font-bold tracking-[-0.02em] text-balance text-white" data-no-translate={live.name ? true : undefined}>{live.name ?? 'Sorteio'}</h1>
      {when && !showing && <p className="m-0 text-[0.9375rem] text-white/70 sm:text-base">{when}</p>}
    </header>
    {live.status === 'Cancelled' ? <Notice icon={Ban} title="Este sorteio foi cancelado" />
      : showing ? <Showing live={live} now={now} onResult={onResult} still={still} />
        : <Waiting invite={invite} link={link} live={live} now={now} still={still} />}
  </div>;
}
