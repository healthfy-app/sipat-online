import { AudioLines, Captions, Check, Globe, Hand, Languages, Pause, Settings } from 'lucide-react';
import { useState } from 'react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal, useCycle, useOnScreen } from '../lib/motion';
import signer from './libras/vlibras-sinalizando.webp';
import signerStill from './libras/vlibras-parado.webp';
import { Heading, Point } from './parts';

/** The frame is from "Práticas sustentáveis no dia a dia", at 5:16, with the line she has just said, as the platform captioned and translated it. */
const tracks = [
  { id: 'pt', label: 'Português', note: 'original', line: 'Saúde para você e para o planeta.' },
  { id: 'es', label: 'Español', note: 'dublado', line: 'Salud para ti y para el planeta.' },
] as const;

/** Captions, translation, dubbing and Libras: what the platform does to every video by itself. */
export function Ai() {
  return (
    <section className="overflow-clip bg-surface py-16 lg:py-20">
      <div className={cn(container, 'grid items-center gap-14 lg:grid-cols-[minmax(0,0.9fr)_minmax(0,1.1fr)] lg:gap-16')}>
        <div className="flex flex-col gap-8">
          <Heading eyebrow="IA aplicada" parts={[{ text: 'Português, espanhol e Libras ' }, { text: 'no mesmo vídeo.', accent: true }]}
            lead="Componentes de IA aplicada fazem a legenda em português a partir da fala e a tradução para o espanhol. O vídeo ganha dublagem em espanhol, com voz feminina ou masculina, e a Libras entra no próprio player." />
          <Reveal as="ul" delay={200} className="flex flex-col gap-5">
            <Point icon={Captions} title="Legenda automática em português">Feita a partir da fala do vídeo, com cara de streaming.</Point>
            <Point icon={Languages} title="Legenda em espanhol">Traduzida sozinha, logo depois da legenda em português.</Point>
            <Point icon={AudioLines} title="Dublagem em espanhol">Voz feminina ou masculina, no tempo da fala original.</Point>
            <Point icon={Hand} title="Libras automática">Pelo VLibras, o tradutor do governo, numa janela do tamanho que a norma pede.</Point>
            <Point icon={Globe} title="A plataforma inteira em espanhol">Telas, jogos, ranking e certificados, com um toque em ES.</Point>
          </Reveal>
        </div>
        <Reveal delay={120}><Player /></Reveal>
      </div>
    </section>
  );
}

/** The player with the audio menu open: the language changes by itself until the visitor picks one. */
function Player() {
  const [ref, onScreen] = useOnScreen<HTMLDivElement>();
  const [picked, setPicked] = useState<number | null>(null);
  const step = useCycle(tracks.length, 3400, onScreen && picked === null);
  const current = picked ?? step;
  const track = tracks[current];
  return (
    <div ref={ref}>
      <div aria-hidden="true" className="relative aspect-video overflow-hidden rounded-[28px] bg-forest-950 shadow-[0_40px_80px_-40px_--alpha(var(--color-forest-950)/60%)]">
        <img src="/videos/sustentaveis-player.webp" alt="" width={1280} height={720} loading="lazy" decoding="async" className="absolute inset-0 size-full object-cover" />
        <div className="absolute inset-0 bg-linear-to-t from-black/75 via-black/10 to-black/20" />
        <span key={`badge-${track.id}`} className="absolute top-4 left-4 inline-flex items-center gap-1.5 rounded-full bg-black/55 px-3 py-1.5 text-xs font-bold text-white backdrop-blur-sm motion-safe:animate-caption">
          <AudioLines className="size-3.5 text-mint-300" />{track.id === 'es' ? 'ES · dublado' : 'PT · áudio original'}
        </span>
        {/* The Libras window as the player has it: the avatar of VLibras itself, over the video with nothing behind it,
            at the bottom right and above the controls.
            The picture was recorded from the avatar the platform serves (src/Web/SipatLibras) signing this very line;
            who asked for less motion gets one sign of it, still. */}
        <picture>
          <source media="(prefers-reduced-motion: reduce)" srcSet={signerStill} />
          <img src={signer} alt="" width={240} height={240} loading="lazy" decoding="async" className="absolute right-3 bottom-11 aspect-square w-[28%] min-w-[96px]" />
        </picture>
        {/* the caption keeps to the left of the Libras window, as the player does */}
        <p key={track.id} className="absolute right-[31%] bottom-12 left-6 text-center text-[clamp(0.8rem,2.2vw,1.35rem)] max-sm:right-28 max-sm:bottom-10 font-bold leading-snug text-white [text-shadow:0_1px_2px_rgba(0,0,0,0.9),0_0_12px_rgba(0,0,0,0.6)] motion-safe:animate-caption">
          {track.line}
        </p>
        <div className="absolute inset-x-4 bottom-4 flex items-center gap-3 text-white">
          <Pause className="size-5 fill-white" />
          <div className="h-1 flex-1 rounded-full bg-white/30"><div className="h-full w-[98%] rounded-full bg-signal" /></div>
          <span className="text-xs font-semibold tabular-nums">5:16 / 5:22</span>
          <Captions className="size-5" />
          <Settings className="size-5" />
        </div>
      </div>
      {/* the menu comes out of the player's corner, over the controls and never over the caption */}
      <div className="relative z-10 -mt-10 mr-3 ml-auto w-[min(280px,calc(100%-1.5rem))] rounded-3xl bg-surface p-3 shadow-[0_30px_60px_-24px_--alpha(var(--color-forest-950)/55%)] ring-1 ring-hairline sm:-mr-4 lg:-mr-8">
        <p id="faixa-de-audio" className="px-2 pt-1 pb-2 text-xs font-extrabold uppercase tracking-[0.06em] text-muted">Faixa de áudio</p>
        <div role="radiogroup" aria-labelledby="faixa-de-audio" className="relative flex flex-col">
          <span aria-hidden="true" className="absolute inset-x-0 top-0 h-12 rounded-2xl bg-mint-50 ring-1 ring-mint-100 transition-[translate] duration-500 ease-in-out" style={{ translate: `0 ${current * 100}%` }} />
          {tracks.map((option, index) => (
            <label key={option.id}
              className="relative flex h-12 cursor-pointer items-center gap-3 rounded-2xl px-3 text-left has-focus-visible:outline-2 has-focus-visible:outline-offset-[-2px] has-focus-visible:outline-brand">
              {/* the click on the track already on, which changes nothing, also stops the languages from taking turns */}
              <input type="radio" name="faixa-de-audio" checked={index === current} onChange={() => setPicked(index)} onClick={() => setPicked(index)} className="sr-only" />
              <span className="flex-1 text-sm font-bold">{option.label} <span className="font-medium text-muted">({option.note})</span></span>
              <Check aria-hidden="true" className={cn('size-4 text-brand transition-[opacity,scale] duration-300 ease-out', index === current ? 'scale-100 opacity-100' : 'scale-50 opacity-0')} />
            </label>
          ))}
        </div>
      </div>
    </div>
  );
}
