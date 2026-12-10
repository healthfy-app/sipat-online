import { AudioLines, Captions, Check, Globe, Hand, Languages, Pause, Settings } from 'lucide-react';
import { useState } from 'react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal, useCycle, useOnScreen } from '../lib/motion';
import { Heading, Point } from './parts';

const tracks = [
  { id: 'pt', label: 'Português', note: 'original', line: 'Antes de começar, confira se o seu EPI está completo.' },
  { id: 'es', label: 'Español', note: 'dublado', line: 'Antes de empezar, verifica que tu EPP esté completo.' },
] as const;

/** Captions, translation, dubbing and Libras: what the platform does to every video by itself. */
export function Ai() {
  return (
    <section className="bg-surface py-24 lg:py-32">
      <div className={cn(container, 'grid grid-cols-[minmax(0,1fr)] items-center gap-14 lg:grid-cols-[minmax(0,0.9fr)_minmax(0,1.1fr)] lg:gap-16')}>
        <div className="flex flex-col gap-8">
          <Heading eyebrow="IA aplicada" parts={[{ text: 'Português, espanhol e Libras no mesmo vídeo.' }]}
            lead="Componentes de IA aplicada fazem a legenda em português a partir da fala e a tradução para o espanhol. O vídeo ganha dublagem em espanhol, com voz feminina ou masculina, e a Libras entra no próprio player." />
          <ul className="flex flex-col gap-5">
            <Point icon={Captions} title="Legenda automática em português">Feita a partir da fala do vídeo, com cara de streaming.</Point>
            <Point icon={Languages} title="Legenda em espanhol">Traduzida sozinha, logo depois da legenda em português.</Point>
            <Point icon={AudioLines} title="Dublagem em espanhol">Voz feminina ou masculina, no tempo da fala original.</Point>
            <Point icon={Hand} title="Libras automática">Pelo VLibras, o tradutor do governo, numa janela do tamanho que a norma pede.</Point>
            <Point icon={Globe} title="A plataforma inteira em espanhol">Telas, jogos, ranking e certificados, com um toque em ES.</Point>
          </ul>
        </div>
        <Reveal delay={120}><Player /></Reveal>
      </div>
    </section>
  );
}

/** The player and, under it, its audio track: the language changes by itself until the visitor picks one. */
function Player() {
  const [ref, onScreen] = useOnScreen<HTMLDivElement>();
  const [picked, setPicked] = useState<number | null>(null);
  const step = useCycle(tracks.length, 3400, onScreen && picked === null);
  const current = picked ?? step;
  const track = tracks[current];
  return (
    <div ref={ref} className="overflow-hidden rounded-2xl bg-surface ring-1 ring-hairline">
      <div aria-hidden="true" className="relative aspect-video overflow-hidden bg-forest-950">
        <img src="/covers/safety.jpg" alt="" loading="lazy" decoding="async" className="absolute inset-0 size-full object-cover" />
        <div className="absolute inset-0 bg-linear-to-t from-black/75 via-black/10 to-black/20" />
        <span key={`badge-${track.id}`} className="absolute top-4 left-4 inline-flex items-center gap-1.5 rounded-md bg-black/60 px-2.5 py-1.5 text-xs font-bold text-white motion-safe:animate-caption">
          <AudioLines className="size-3.5 text-mint-300" />{track.id === 'es' ? 'ES · dublado' : 'PT · áudio original'}
        </span>
        <div className="absolute top-4 right-4 flex h-1/2 w-[22%] min-w-[84px] flex-col items-center justify-center gap-1.5 rounded-lg bg-white text-forest-900">
          <Hand className="size-7 text-brand" />
          <span className="text-[11px] font-bold">Libras</span>
        </div>
        {/* on a phone the caption keeps to the left of the Libras window, as players do */}
        <p key={track.id} className="absolute inset-x-6 bottom-12 text-center text-[clamp(0.8rem,2.2vw,1.35rem)] max-sm:right-28 max-sm:bottom-10 font-bold leading-snug text-white [text-shadow:0_1px_2px_rgba(0,0,0,0.9),0_0_12px_rgba(0,0,0,0.6)] motion-safe:animate-caption">
          {track.line}
        </p>
        <div className="absolute inset-x-4 bottom-4 flex items-center gap-3 text-white">
          <Pause className="size-5 fill-white" />
          <div className="h-1 flex-1 rounded-full bg-white/30"><div className="h-full w-[34%] rounded-full bg-signal" /></div>
          <span className="text-xs font-semibold tabular-nums">2:04 / 6:00</span>
          <Captions className="size-5" />
          <Settings className="size-5" />
        </div>
      </div>
      <div className="flex flex-wrap items-center justify-between gap-3 px-4 py-3 sm:px-5">
        <p id="faixa-de-audio" className="text-sm font-semibold text-ink-soft">Faixa de áudio</p>
        <div role="radiogroup" aria-labelledby="faixa-de-audio" className="flex flex-wrap gap-1.5">
          {tracks.map((option, index) => (
            <button key={option.id} type="button" role="radio" aria-checked={index === current} onClick={() => setPicked(index)}
              className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-line px-3 text-sm font-semibold text-ink transition-[background-color,border-color,color,scale] duration-150 hover:border-line-strong active:scale-[0.97] aria-checked:border-forest-900 aria-checked:bg-forest-900 aria-checked:text-white dark:aria-checked:border-mint-300 dark:aria-checked:bg-mint-300 dark:aria-checked:text-forest-950 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand">
              {index === current && <Check aria-hidden="true" className="size-4" />}{option.label}<span className="font-normal opacity-70">({option.note})</span>
            </button>
          ))}
        </div>
      </div>
    </div>
  );
}
