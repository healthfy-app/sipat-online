import { ChevronRight, Gift, RotateCcw, Trophy, X } from 'lucide-react';
import { useReducedMotion } from 'motion/react';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { getDraw, getDrawFaces, type Draw, type DrawFace, type DrawRound } from '@/api';
import { Button } from '@/components/ui/button';
import { Avatar } from '@/profile/Avatar';
import { cn } from '@/lib/utils';
import PrizePhoto from './PrizePhoto';
import { plural, prizeLabel } from './drawWords';

const SPIN_STEPS = 26;
const LAND_MS = 900;
/** How long each winner stays on the screen before the next prize, when the show plays by itself. */
const HOLD_MS = 7000;

/** The time left until the draw, said the way a countdown on a screen says it. */
function left(ms: number): string {
  const total = Math.max(0, Math.ceil(ms / 1000));
  const days = Math.floor(total / 86_400);
  const clock = [Math.floor(total / 3600) % 24, Math.floor(total / 60) % 60, total % 60].map(part => String(part).padStart(2, '0')).join(':');
  return days > 0 ? `${days}d ${clock}` : clock;
}

/** Confetti in the company's colour, the yellow and white, thrown from the top when a winner shows (with Web Animations: no style sheet). */
function Confetti({ burst }: { burst: number }) {
  const box = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const root = box.current;
    if (!root || burst === 0) return;
    const colours = ['var(--brand-primary, #14694b)', '#f5c518', '#ffffff', '#7fd1ae'];
    const pieces = Array.from({ length: 90 }, (_, index) => {
      const piece = document.createElement('span');
      const size = 6 + Math.random() * 8;
      piece.style.cssText = `position:absolute;top:-20px;left:${Math.random() * 100}%;width:${size}px;height:${size * 0.45}px;background:${colours[index % colours.length]};border-radius:2px;`;
      root.appendChild(piece);
      const drift = (Math.random() - 0.5) * 320;
      piece.animate([
        { transform: 'translate(0,0) rotate(0deg)', opacity: 1 },
        { transform: `translate(${drift}px, ${window.innerHeight + 40}px) rotate(${720 * (Math.random() - 0.5) * 2}deg)`, opacity: 0.9 },
      ], { duration: 2400 + Math.random() * 1800, delay: Math.random() * 300, easing: 'cubic-bezier(.2,.6,.4,1)', fill: 'forwards' });
      return piece;
    });
    const clear = window.setTimeout(() => pieces.forEach(piece => piece.remove()), 4800);
    return () => { window.clearTimeout(clear); pieces.forEach(piece => piece.remove()); };
  }, [burst]);
  return <div aria-hidden="true" className="pointer-events-none fixed inset-0 z-[60] overflow-hidden" ref={box} />;
}

/** A face of the urn, big or small; who has no picture shows their initials. */
function Face({ face, className }: { face: DrawFace; className?: string }) {
  return <Avatar className={cn('bg-white/15 text-white', className)} name={face.name} picture={face.picture} />;
}

/**
 * The draw shown on a big screen: before the hour, the countdown with the prizes; at the hour (the platform draws by
 * itself), each prize in turn, the faces of the urn passing faster then slower until they stop on who won, with the
 * photo, the name, the unit and the prize, and confetti; at the end, everyone who won. Whoever opens it after the draw
 * sees it the same way, as many times as they want.
 */
export default function DrawShow({ id, onClose }: { id: string; onClose: () => void }) {
  const reduced = useReducedMotion();
  const [draw, setDraw] = useState<Draw | null>(null);
  const [faces, setFaces] = useState<DrawFace[] | null>(null);
  const [now, setNow] = useState(() => Date.now());
  const [step, setStep] = useState(-1);
  const [spinning, setSpinning] = useState<DrawFace | null>(null);
  const [burst, setBurst] = useState(0);
  // opened before the hour: when the platform draws, the show plays by itself, prize after prize
  const [auto, setAuto] = useState(false);
  const timer = useRef(0);
  useEffect(() => () => window.clearTimeout(timer.current), []);

  const load = useCallback(() => {
    getDraw(id).then(next => {
      setDraw(previous => {
        if (previous?.status === 'Scheduled' && next.status !== 'Scheduled') setAuto(true);
        if (!previous && next.status === 'Scheduled') setAuto(false);
        return next;
      });
      if (next.status === 'Published' || next.status === 'Running' && !next.scheduledAt) getDrawFaces(id).then(setFaces, () => setFaces([]));
    }, () => undefined);
  }, [id]);
  useEffect(load, [load]);

  // the clock of the countdown; close to the hour, and while the platform draws, the draw is read again
  useEffect(() => {
    const tick = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(tick);
  }, []);
  const waiting = draw?.status === 'Scheduled' || (draw?.status === 'Running' && !!draw.scheduledAt);
  const at = draw?.scheduledAt ? new Date(draw.scheduledAt).getTime() : null;
  useEffect(() => {
    if (!waiting) return;
    const soon = at === null || at - Date.now() < 90_000;
    const again = window.setInterval(load, soon ? 4000 : 30_000);
    return () => window.clearInterval(again);
  }, [waiting, at, load]);

  useEffect(() => {
    const close = (event: KeyboardEvent) => { if (event.key === 'Escape') onClose(); };
    window.addEventListener('keydown', close);
    return () => window.removeEventListener('keydown', close);
  }, [onClose]);

  const rounds = useMemo(() => (draw?.rounds ?? []).filter(round => round.winner), [draw]);
  const round: DrawRound | null = step >= 0 ? rounds[step] ?? null : null;
  const winnerFace = (target: DrawRound): DrawFace => (faces ?? []).find(face => face.personId === target.winner?.personId)
    ?? { personId: target.winner?.personId ?? '', name: target.winner?.name ?? '', unitName: target.winner?.unitName ?? null, picture: target.winner?.picture ?? null };

  // the faces pass, each a little slower, and stop on who won
  const reveal = useCallback((index: number) => {
    window.clearTimeout(timer.current);
    const target = rounds[index];
    setStep(index);
    const others = (faces ?? []).filter(face => face.personId !== target?.winner?.personId);
    if (!target || reduced || others.length < 2) { setSpinning(null); if (target) setBurst(count => count + 1); return; }
    let tick = 0;
    const next = () => {
      tick += 1;
      if (tick >= SPIN_STEPS) { setSpinning(null); setBurst(count => count + 1); return; }
      setSpinning(others[(tick * 7) % others.length] ?? null);
      timer.current = window.setTimeout(next, 55 + (LAND_MS - 55) * (tick / SPIN_STEPS) ** 3);
    };
    setSpinning(others[0] ?? null);
    timer.current = window.setTimeout(next, 55);
  }, [rounds, faces, reduced]);

  // playing by itself: starts once the faces came, and each winner stays a while before the next prize
  useEffect(() => {
    if (!auto || faces === null || rounds.length === 0 || spinning) return;
    if (step < 0) { reveal(0); return; }
    if (step >= rounds.length) return;
    const next = window.setTimeout(() => reveal(step + 1), HOLD_MS);
    return () => window.clearTimeout(next);
  }, [auto, faces, rounds.length, spinning, step, reveal]);

  const photoOf = (prize: number) => draw?.prizeList.find(item => item.prize === prize)?.photo ?? null;
  const done = step >= rounds.length && rounds.length > 0;

  return <div aria-label="Sorteio" aria-modal="true" className="fixed inset-0 z-50 grid grid-rows-[auto_1fr_auto] overflow-hidden bg-[radial-gradient(120%_90%_at_50%_0%,#14694b_0%,#0b241f_62%,#06140f_100%)] text-white" role="dialog">
    <Confetti burst={burst} />
    {/* the urn behind everything: its faces drift slowly, the room sees who is in it */}
    {faces && faces.length > 0 && !reduced && <div aria-hidden="true" className="pointer-events-none absolute inset-0 flex flex-wrap content-center justify-center gap-4 opacity-[0.08] blur-[1px]">
      {faces.concat(faces).slice(0, 80).map((face, index) => <Face className="size-16 text-base" face={face} key={`${face.personId}-${index}`} />)}
    </div>}

    <header className="relative flex items-center gap-3 px-6 py-4 max-[760px]:px-4">
      <span className="grid size-10 place-items-center rounded-xl bg-signal/15"><Gift aria-hidden="true" className="size-5 text-signal" /></span>
      <div className="grid min-w-0 flex-1">
        <strong className="truncate text-lg leading-tight">{draw?.name ?? 'Sorteio'}</strong>
        <span className="truncate text-sm text-white/65">{draw?.trainingTitle}{draw?.day ? ` · Dia ${draw.day.number}` : ''}{draw?.time ? ` · ${draw.time}` : ''}</span>
      </div>
      <Button aria-label="Fechar o sorteio" className="text-white hover:bg-white/10 hover:text-white" onClick={onClose} size="icon" variant="ghost"><X aria-hidden="true" /></Button>
    </header>

    <main aria-live="polite" className="relative grid place-items-center overflow-y-auto px-6 py-4 max-[760px]:px-4">
      {!draw ? <span className="text-white/70">Abrindo o sorteio...</span>

        : waiting ? <div className="grid justify-items-center gap-6 text-center">
          <span className="rounded-full bg-white/10 px-4 py-1.5 text-sm font-semibold tracking-wide uppercase">
            {at !== null && at > now ? 'O sorteio começa em' : 'Sorteando agora...'}
          </span>
          {at !== null && at > now
            ? <strong className="font-display text-[clamp(3.5rem,12vw,9rem)] leading-none tabular-nums">{left(at - now)}</strong>
            : <Trophy aria-hidden="true" className="size-24 text-signal motion-safe:animate-bounce" />}
          <ol className="m-0 flex list-none flex-wrap justify-center gap-4 p-0">
            {draw.prizeList.map(prize => <li className="grid w-40 justify-items-center gap-2" key={prize.prize}>
              <span className="relative">
                <PrizePhoto alt={prize.name ?? `${prize.prize}º prêmio`} className="size-32 rounded-2xl ring-4 ring-white/10" url={prize.photo} />
                <span className="absolute -top-2 -left-2 grid size-8 place-items-center rounded-full bg-signal text-sm font-bold text-[#0b241f] shadow">{prize.prize}º</span>
              </span>
              <span className="line-clamp-2 text-sm font-medium">{prize.name ?? `${prize.prize}º prêmio`}</span>
            </li>)}
          </ol>
        </div>

        : rounds.length === 0 ? <div className="grid justify-items-center gap-3 text-center">
          <Trophy aria-hidden="true" className="size-14 text-white/40" />
          <strong className="text-2xl">{draw.status === 'Cancelled' ? 'Este sorteio foi cancelado' : 'Ninguém entrou na urna deste sorteio'}</strong>
          <span className="text-white/65">{plural(draw.people, 'pessoa', 'pessoas')} na urna.</span>
        </div>

        : step < 0 ? <div className="grid justify-items-center gap-6 text-center">
          <strong className="font-display text-[clamp(2.25rem,6vw,4.5rem)] leading-tight">{plural(rounds.length, 'prêmio', 'prêmios')} para sortear</strong>
          <span className="text-lg text-white/70">{plural(draw.people, 'pessoa', 'pessoas')} na urna</span>
          <div className="flex -space-x-3">{(faces ?? []).slice(0, 12).map(face => <Face className="size-14 ring-2 ring-[#0b241f]" face={face} key={face.personId} />)}</div>
          <Button className="h-14 bg-signal px-10 text-lg text-[#0b241f] hover:bg-signal/90" onClick={() => reveal(0)}>Revelar os ganhadores</Button>
        </div>

        : done ? <div className="grid w-full max-w-5xl gap-6">
          <strong className="text-center font-display text-[clamp(2rem,5vw,3.5rem)] leading-tight">Ganhadores</strong>
          <ol className="m-0 grid list-none gap-4 p-0 sm:grid-cols-2 lg:grid-cols-3">
            {rounds.map(item => <li className="flex items-center gap-4 rounded-2xl bg-white/8 p-4 ring-1 ring-white/10 motion-safe:animate-rise-in" key={item.index}>
              <Face className="size-20 text-xl ring-4 ring-signal" face={winnerFace(item)} />
              <span className="grid min-w-0 gap-0.5">
                <span className="text-xs font-semibold tracking-wide text-signal uppercase">{prizeLabel(item.prize, item.prizeName)}</span>
                <strong className="truncate text-lg">{item.winner?.name}</strong>
                <span className="truncate text-sm text-white/65">{[item.winner?.unitName, item.winner?.sectorName].filter(Boolean).join(' · ')}</span>
              </span>
            </li>)}
          </ol>
        </div>

        : round && <div className="grid w-full max-w-4xl justify-items-center gap-6 text-center">
          <span className="inline-flex items-center gap-2 rounded-full bg-white/10 px-4 py-1.5 text-sm font-semibold tracking-wide uppercase">
            <Gift aria-hidden="true" className="size-4 text-signal" />{prizeLabel(round.prize, round.prizeName)}{round.unitName ? ` · ${round.unitName}` : ''}
          </span>
          <div className="flex items-center justify-center gap-10 max-[760px]:flex-col max-[760px]:gap-5">
            {photoOf(round.prize) && <PrizePhoto alt={round.prizeName ?? `${round.prize}º prêmio`} className="size-44 rounded-3xl shadow-[0_24px_50px_-20px_rgb(0_0_0/85%)] ring-4 ring-white/15 max-[760px]:size-28" url={photoOf(round.prize)} />}
            <div className="relative grid place-items-center">
              <span aria-hidden="true" className={cn('absolute inset-[-14px] rounded-full border-4 border-dashed border-signal/70', spinning && !reduced && 'animate-spin')} />
              <Face className={cn('size-64 text-6xl ring-8 transition-[box-shadow] max-[760px]:size-44 max-[760px]:text-4xl', spinning ? 'ring-white/20' : 'ring-signal shadow-[0_0_80px_10px_rgb(245_197_24/35%)]')}
                face={spinning ?? winnerFace(round)} key={spinning ? spinning.personId : 'winner'} />
            </div>
          </div>
          {spinning
            ? <strong className="h-20 text-3xl text-white/80">{spinning.name}</strong>
            : <div className="grid h-20 gap-1 motion-safe:animate-rise-in">
              <strong className="font-display text-[clamp(2rem,5vw,3.5rem)] leading-none">{round.winner?.name}</strong>
              <span className="text-lg text-white/70">{[round.winner?.unitName, round.winner?.sectorName].filter(Boolean).join(' · ')}</span>
            </div>}
        </div>}
    </main>

    <footer className="relative flex flex-wrap items-center justify-center gap-3 px-6 py-5">
      {draw && !waiting && rounds.length > 0 && step >= 0 && !done && !spinning && <Button className="h-12 bg-signal px-8 text-base text-[#0b241f] hover:bg-signal/90" onClick={() => reveal(step + 1)}>
        {step + 1 < rounds.length ? 'Próximo prêmio' : 'Ver todos os ganhadores'}<ChevronRight aria-hidden="true" />
      </Button>}
      {done && <Button className="border-white/30 bg-transparent text-white hover:bg-white/10" onClick={() => { setAuto(false); reveal(0); }} variant="outline"><RotateCcw aria-hidden="true" />Ver de novo</Button>}
      {draw?.urnCode && !waiting && <span className="w-full text-center text-xs text-white/50">Urna registrada · código <span className="font-mono tracking-wide">{draw.urnCode}</span></span>}
    </footer>
  </div>;
}
