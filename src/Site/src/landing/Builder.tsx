import { Brain, CalendarDays, Check, Eye, Gamepad2, GripVertical, Layers, MessageCircleQuestion, MousePointer2, Plus, Puzzle, Search, Users, type LucideIcon } from 'lucide-react';
import { useState } from 'react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { prefersLessMotion, Reveal, useCycle, useOnScreen } from '../lib/motion';
import { FromPlan, Heading, Point } from './parts';

type Piece = { kind: 'video'; title: string; cover: string; minutes: number } | { kind: 'game'; title: string; icon: LucideIcon };

/** A week as an administrator builds it: Monday 07/12/2026 to Friday, a video and a game each day. */
const week: { day: string; date: string; pieces: Piece[] }[] = [
  { day: 'Dia 1', date: 'seg, 07/12', pieces: [{ kind: 'video', title: 'Uso correto de EPI', cover: '/covers/safety.jpg', minutes: 6 }, { kind: 'game', title: 'Caça aos riscos', icon: Search }] },
  { day: 'Dia 2', date: 'ter, 08/12', pieces: [{ kind: 'video', title: 'Postura no trabalho', cover: '/covers/ergonomics.jpg', minutes: 6 }, { kind: 'game', title: 'Quiz', icon: MessageCircleQuestion }] },
  { day: 'Dia 3', date: 'qua, 09/12', pieces: [{ kind: 'video', title: 'Ansiedade no dia a dia', cover: '/covers/wellbeing.jpg', minutes: 7 }, { kind: 'game', title: 'Seguro ou arriscado?', icon: Layers }] },
  { day: 'Dia 4', date: 'qui, 10/12', pieces: [{ kind: 'video', title: 'Comer bem no turno', cover: '/covers/nutrition.jpg', minutes: 5 }, { kind: 'game', title: 'Jogo da memória', icon: Brain }] },
  { day: 'Dia 5', date: 'sex, 11/12', pieces: [{ kind: 'video', title: 'Liderança que previne', cover: '/covers/leadership.jpg', minutes: 8 }, { kind: 'game', title: 'Quebra-cabeça', icon: Puzzle }] },
];
const total = week.reduce((sum, day) => sum + day.pieces.length, 0);

export function Builder() {
  return (
    <section id="recursos" className="overflow-hidden bg-canvas py-24 lg:py-32">
      <div className={cn(container, 'grid grid-cols-[minmax(0,1fr)] items-center gap-14 lg:grid-cols-[minmax(0,0.82fr)_minmax(0,1.18fr)] lg:gap-16')}>
        <div className="flex flex-col gap-8">
          <Heading eyebrow="Montagem simplificada" parts={[{ text: 'Monte a semana inteira ' }, { text: 'em minutos.', accent: true }]}
            lead="Arraste os vídeos para cada dia, coloque um jogo onde quiser e escolha a data de cada dia. O rascunho se salva sozinho." />
          <Reveal as="ul" delay={200} className="flex flex-col gap-5">
            <Point icon={GripVertical} title="Arraste e solte">Vídeo a vídeo, dia a dia, na ordem que fizer sentido.</Point>
            <Point icon={Gamepad2} title="Jogo entre os vídeos, ou no meio de um">Pause a prévia no momento certo e coloque o jogo ali.</Point>
            <Point icon={CalendarDays} title="Cada dia na sua data">Ou tudo aberto de uma vez, como preferir.</Point>
            <Point icon={Users} title="Um treinamento para cada unidade e setor">E duplique um treinamento inteiro para começar o próximo.</Point>
            <Point icon={Eye} title="Veja como o participante vai ver">Antes de publicar, do jeito que vai chegar no celular.</Point>
          </Reveal>
          <Reveal delay={260}><FromPlan plan="Prata" /></Reveal>
        </div>
        <Reveal delay={120}><Board /></Reveal>
      </div>
    </section>
  );
}

/**
 * The editor, filling itself: each piece drops into its day, with a ring where it landed, and the draft saves. When
 * the week is full it rests, then starts over. With less motion the week is shown full and still.
 */
function Board() {
  const [ref, onScreen] = useOnScreen<HTMLDivElement>();
  const [pointer, setPointer] = useState(false);
  const step = useCycle(total + 4, 850, onScreen && !pointer);
  const still = prefersLessMotion();
  const placed = still ? total : Math.min(step, total);
  const status = still || step > total ? 'saved' : step === 0 ? 'draft' : 'saving';
  let index = 0;
  return (
    <div ref={ref} aria-hidden="true" onPointerEnter={() => setPointer(true)} onPointerLeave={() => setPointer(false)}
      className="@container rounded-[32px] bg-surface p-4 shadow-[0_30px_80px_-40px_rgba(14,42,34,0.45)] ring-1 ring-hairline sm:p-6">
      <div className="flex flex-wrap items-center gap-3 border-b border-hairline pb-4">
        <div className="min-w-0 flex-1">
          <p className="text-xs font-bold uppercase tracking-[0.06em] text-muted">Treinamento</p>
          <p className="truncate font-display text-lg font-extrabold">SIPAT 2026 · Boa Safra</p>
        </div>
        {status === 'saving' && (
          <span className="inline-flex items-center gap-2 rounded-full bg-signal-soft px-3 py-1.5 text-xs font-bold text-signal-ink">
            <span className="size-2 rounded-full bg-signal-deep motion-safe:animate-pulse-dot" />Salvando…
          </span>
        )}
        {status === 'saved' && (
          <span key="saved" className="inline-flex items-center gap-1.5 rounded-full bg-mint-100 px-3 py-1.5 text-xs font-bold text-leaf motion-safe:animate-caption">
            <Check className="size-3.5" />Rascunho salvo
          </span>
        )}
        {status === 'draft' && <span className="rounded-full bg-canvas px-3 py-1.5 text-xs font-bold text-muted">Rascunho</span>}
        <span className="inline-flex h-10 items-center rounded-2xl bg-signal px-4 text-sm font-extrabold text-forest-900">Publicar</span>
      </div>
      {/* the board measures itself: five days when it is wide, the first three when it is not */}
      <div className="mt-4 grid grid-cols-3 gap-2.5 @xl:grid-cols-5">
        {week.map((day, dayIndex) => (
          <div key={day.day} className={cn('flex min-w-0 flex-col gap-2 rounded-2xl bg-canvas p-2', dayIndex > 2 && '@max-xl:hidden')}>
            <div className="px-1 pt-1">
              <p className="text-[13px] font-extrabold">{day.day}</p>
              <p className="text-[11px] text-muted">{day.date}</p>
            </div>
            {day.pieces.map(piece => {
              const at = index++;
              return <PieceCard key={at} piece={piece} shown={at < placed} landed={!still && at === placed - 1 && step <= total} />;
            })}
            <div className="grid h-9 place-items-center rounded-xl border border-dashed border-line-strong text-muted"><Plus className="size-4" /></div>
          </div>
        ))}
      </div>
    </div>
  );
}

function PieceCard({ piece, shown, landed }: { piece: Piece; shown: boolean; landed: boolean }) {
  return (
    <div data-shown={shown}
      className="relative transition-[opacity,scale,translate] duration-[420ms] ease-out data-[shown=false]:-translate-y-3 data-[shown=false]:scale-[0.96] data-[shown=false]:opacity-0">
      {landed && <span className="pointer-events-none absolute -inset-1 rounded-[14px] border-2 border-brand motion-safe:animate-ring" />}
      {piece.kind === 'video' ? (
        <div className="overflow-hidden rounded-xl bg-surface shadow-[0_2px_8px_-4px_rgba(14,42,34,0.25)] ring-1 ring-hairline">
          <img src={piece.cover} alt="" className="block h-12 w-full object-cover sm:h-14" />
          <div className="p-2">
            <p className="line-clamp-2 text-[11px] font-bold leading-tight">{piece.title}</p>
            <p className="mt-0.5 text-[10px] text-muted">{piece.minutes} min</p>
          </div>
        </div>
      ) : (
        <div className="flex items-center gap-1.5 rounded-xl bg-signal-soft p-2 ring-1 ring-signal/50">
          <piece.icon className="size-3.5 shrink-0 text-signal-ink" />
          <p className="text-[11px] font-bold leading-tight text-signal-ink">{piece.title}</p>
        </div>
      )}
      {landed && <MousePointer2 className="absolute -right-1.5 -bottom-2.5 size-5 fill-white text-ink drop-shadow-[0_2px_3px_rgba(0,0,0,0.3)] motion-safe:animate-pop" />}
    </div>
  );
}
