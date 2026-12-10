import { Brain, Building2, Gift, Layers, ListOrdered, MessageCircleQuestion, Puzzle, Search, Signpost, Trophy, Users } from 'lucide-react';
import { useState, type KeyboardEvent } from 'react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal, useCycle, useOnScreen } from '../lib/motion';
import { metal } from '../plans';
import { Bust, hairs, tones, type Outfit } from './Bust';
import { FromPlan, Heading } from './parts';

/** The seven kinds of game of the platform (games/gameTypes.ts in src/Web). */
const kinds = [
  { icon: MessageCircleQuestion, name: 'Quiz', text: 'Perguntas sobre o vídeo que acabou de passar.' },
  { icon: Signpost, name: 'Simulador de cenários', text: 'Uma situação do dia a dia e a decisão certa a tomar.' },
  { icon: Search, name: 'Caça aos riscos', text: 'Encontre os perigos escondidos na cena.' },
  { icon: Brain, name: 'Jogo da memória', text: 'Pares de EPIs, placas e cuidados.' },
  { icon: Puzzle, name: 'Quebra-cabeça', text: 'Monte a capa do vídeo, peça por peça.' },
  { icon: Layers, name: 'Seguro ou arriscado?', text: 'Situação por situação, decida rápido.' },
  { icon: ListOrdered, name: 'Ordenação', text: 'Coloque os passos na ordem certa.' },
];

export function Games() {
  return (
    <section id="jogos" className="relative isolate overflow-hidden bg-forest-950 py-24 text-white lg:py-32">
      <div aria-hidden="true" className="pointer-events-none absolute -top-40 left-1/2 -z-10 size-[900px] -translate-x-1/2 rounded-full bg-[radial-gradient(closest-side,rgba(31,140,96,0.28),transparent)]" />
      <div className={container}>
        <Heading light eyebrow="Gamificação" parts={[{ text: 'Jogos que fazem pensar. ' }, { text: 'Um ranking que movimenta a empresa.', accent: true }]}
          lead="Mais de 200 jogos prontos entram entre os vídeos, em três níveis. Cada acerto vale pontos, e o ranking mostra quem está na frente: pessoas, setores e unidades." />
        <ul className="mt-12 grid grid-cols-1 gap-3 sm:grid-cols-2 lg:mt-14 lg:grid-cols-4">
          {kinds.map((kind, index) => (
            <Reveal as="li" key={kind.name} delay={index * 60} className="flex flex-col gap-3 rounded-3xl bg-white/[0.04] p-6 ring-1 ring-white/10">
              <span className="grid size-11 place-items-center rounded-2xl bg-signal/12 text-signal"><kind.icon aria-hidden="true" className="size-[22px]" /></span>
              <span className="text-lg font-extrabold">{kind.name}</span>
              <span className="text-[15px] leading-relaxed text-[#b9cfc4]">{kind.text}</span>
            </Reveal>
          ))}
          <Reveal as="li" delay={kinds.length * 60} className="flex flex-col justify-between gap-4 rounded-3xl bg-signal p-6 text-forest-900">
            <span className="font-display text-[28px] font-extrabold leading-none tracking-[-0.02em]">Três níveis</span>
            <span className="text-[15px] font-semibold leading-relaxed">O mesmo assunto, do mais fácil ao mais desafiador.</span>
            <span className="flex flex-wrap gap-1.5 text-[13px] font-extrabold">
              {['Fácil', 'Médio', 'Difícil'].map(level => <span key={level} className="rounded-full bg-forest-900/10 px-3 py-1">{level}</span>)}
            </span>
          </Reveal>
        </ul>
        <div className="mt-5 grid gap-5 lg:grid-cols-[minmax(0,1.3fr)_minmax(0,1fr)]">
          <Reveal><RankingStage /></Reveal>
          <Reveal delay={120}><AvatarCard /></Reveal>
        </div>
        <Reveal className="mt-8"><FromPlan plan="Diamante" light /></Reveal>
      </div>
    </section>
  );
}

type Board = 'Pessoas' | 'Setores' | 'Unidades';
const boardNames: Board[] = ['Pessoas', 'Setores', 'Unidades'];

interface Entry { name: string; group?: string; points: number; tone?: number; hair?: number; outfit?: Outfit }

const boards: Record<Board, { entries: Entry[]; mine: { place: number; name: string; points: number } }> = {
  Pessoas: {
    entries: [
      { name: 'Maria Souza', group: 'Expedição', points: 5240, tone: 1, hair: 2, outfit: 'fabrica' },
      { name: 'João Lima', group: 'Manutenção', points: 5110, tone: 3, hair: 4, outfit: 'fabrica' },
      { name: 'Ana Costa', group: 'Qualidade', points: 4980, tone: 0, hair: 0, outfit: 'escritorio' },
      { name: 'Pedro Alves', group: 'Produção', points: 4720 },
      { name: 'Carla Dias', group: 'RH', points: 4655 },
    ],
    mine: { place: 12, name: 'Você', points: 3980 },
  },
  Setores: {
    entries: [
      { name: 'Expedição', group: 'Fábrica', points: 5120 }, { name: 'RH', group: 'Escritório', points: 4880 },
      { name: 'Manutenção', group: 'Fábrica', points: 4310 }, { name: 'Qualidade', group: 'Fábrica', points: 3640 },
      { name: 'Financeiro', group: 'Escritório', points: 2890 },
    ],
    mine: { place: 3, name: 'Seu setor: Manutenção', points: 4310 },
  },
  Unidades: {
    entries: [
      { name: 'Campinas', points: 4420 }, { name: 'Betim', points: 4180 }, { name: 'Recife', points: 3910 },
      { name: 'Joinville', points: 3760 }, { name: 'Manaus', points: 3420 },
    ],
    mine: { place: 2, name: 'Sua unidade: Betim', points: 4180 },
  },
};

const points = (value: number) => value.toLocaleString('pt-BR');

/** The ranking as the participants see it: tabs that change by themselves until someone picks one, and the podium. */
function RankingStage() {
  const [ref, onScreen] = useOnScreen<HTMLDivElement>();
  const [picked, setPicked] = useState<Board | null>(null);
  const step = useCycle(boardNames.length, 3800, onScreen && !picked);
  const board = picked ?? boardNames[step];
  const { entries, mine } = boards[board];
  const groups = board !== 'Pessoas';
  const index = boardNames.indexOf(board);

  const move = (event: KeyboardEvent) => {
    const delta = event.key === 'ArrowRight' ? 1 : event.key === 'ArrowLeft' ? -1 : 0;
    if (!delta) return;
    const next = boardNames[(index + delta + boardNames.length) % boardNames.length];
    setPicked(next);
    document.getElementById(`aba-${next}`)?.focus();
  };

  return (
    <div ref={ref} className="flex h-full flex-col gap-6 rounded-[32px] bg-forest-900 p-6 ring-1 ring-white/10 sm:p-8">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <span className="grid size-11 place-items-center rounded-2xl bg-signal text-forest-900"><Trophy aria-hidden="true" className="size-[22px]" /></span>
          <div>
            <h3 className="text-lg font-extrabold">Ranking dos jogos</h3>
            <p className="text-[13px] text-[#9fbcae]">Exemplo · Boa Safra</p>
          </div>
        </div>
        <div role="tablist" aria-label="Ranking por" onKeyDown={move} className="relative grid grid-cols-3 rounded-2xl bg-white/[0.06] p-1 text-[13px] font-bold">
          <span aria-hidden="true" className="absolute inset-y-1 left-1 w-[calc((100%-0.5rem)/3)] rounded-xl bg-white transition-[translate] duration-500 ease-in-out" style={{ translate: `${index * 100}% 0` }} />
          {boardNames.map(name => (
            <button key={name} id={`aba-${name}`} type="button" role="tab" aria-selected={name === board} aria-controls="ranking-quadro" tabIndex={name === board ? 0 : -1} onClick={() => setPicked(name)}
              className="relative z-10 rounded-xl px-3.5 py-2 text-[#c9dbd2] transition-colors duration-300 aria-selected:text-forest-900 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal">
              {name}
            </button>
          ))}
        </div>
      </div>

      <div id="ranking-quadro" role="tabpanel" aria-labelledby={`aba-${board}`} key={board} className="flex flex-1 flex-col gap-5">
        <ol className="sr-only">
          {entries.map((entry, place) => <li key={entry.name}>{place + 1}º {entry.name}, {points(entry.points)} {groups ? 'pontos por pessoa' : 'pontos'}</li>)}
        </ol>
        <div aria-hidden="true" className="flex items-end justify-center gap-3 pt-2 sm:gap-4">
          {[1, 0, 2].map(place => <Podium key={place} entry={entries[place]} place={place} board={board} />)}
        </div>
        <div aria-hidden="true" className="flex flex-col gap-2">
          {entries.slice(3).map((entry, row) => (
            <div key={entry.name} className="flex items-center gap-3 rounded-2xl bg-white/[0.04] px-4 py-3 motion-safe:animate-caption" style={{ animationDelay: `${420 + row * 90}ms` }}>
              <span className="w-6 text-sm font-extrabold text-[#9fbcae] tabular-nums">{row + 4}º</span>
              <span className="min-w-0 flex-1 truncate text-sm font-bold">{entry.name}{entry.group && <span className="font-medium text-[#9fbcae]"> · {entry.group}</span>}</span>
              <span className="text-sm font-extrabold tabular-nums">{points(entry.points)}</span>
            </div>
          ))}
          <div className="flex items-center gap-3 rounded-2xl bg-signal/12 px-4 py-3 ring-1 ring-signal/40 motion-safe:animate-caption" style={{ animationDelay: '620ms' }}>
            <span className="w-6 text-sm font-extrabold text-signal tabular-nums">{mine.place}º</span>
            <span className="min-w-0 flex-1 truncate text-sm font-bold text-signal">{mine.name}</span>
            <span className="text-sm font-extrabold tabular-nums text-signal">{points(mine.points)}</span>
          </div>
        </div>
        <p className="text-[13px] text-[#9fbcae]">{groups ? 'Setores e unidades disputam pela média de pontos por pessoa: um grupo pequeno disputa de igual com um grande.' : 'Cada jogo guarda a melhor pontuação de cada pessoa.'}</p>
      </div>

      <p className="flex items-start gap-3 rounded-2xl bg-white/[0.06] p-4 text-sm leading-relaxed text-[#d6e6de]">
        <Gift aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-signal" />
        <span><strong className="text-white">Recado do prêmio na tela.</strong> Ex.: o setor campeão ganha um café da manhã especial na sexta.</span>
      </p>
    </div>
  );
}

const podium = [
  { height: 'h-[124px]', metal: metal.Ouro, delay: 0 },
  { height: 'h-[96px]', metal: metal.Prata, delay: 140 },
  { height: 'h-[74px]', metal: metal.Bronze, delay: 280 },
];

function Podium({ entry, place, board }: { entry: Entry; place: number; board: Board }) {
  const step = podium[place];
  const Icon = board === 'Unidades' ? Building2 : Users;
  return (
    <div className="flex w-[30%] max-w-[150px] flex-col items-center gap-2">
      <span className="grid size-14 place-items-center overflow-hidden rounded-full bg-forest-800 ring-2 ring-white/15 motion-safe:animate-pop" style={{ animationDelay: `${step.delay + 300}ms` }}>
        {board === 'Pessoas'
          ? <Bust tone={entry.tone ?? 1} hair={entry.hair ?? 2} outfit={entry.outfit ?? 'fabrica'} className="mt-3 size-14" />
          : <Icon className="size-6 text-mint-300" />}
      </span>
      <span className="w-full truncate text-center text-[13px] font-bold">{entry.name}</span>
      <span className="text-xs font-semibold text-[#9fbcae] tabular-nums">{points(entry.points)}</span>
      <span className={cn('grid w-full origin-bottom place-items-start justify-center rounded-t-2xl pt-3 font-display text-2xl font-extrabold motion-safe:animate-grow-y', step.height, step.metal)} style={{ animationDelay: `${step.delay}ms` }}>
        {place + 1}º
      </span>
    </div>
  );
}

const looks: { outfit: Outfit; tone: number; hair: number }[] = [
  { outfit: 'fabrica', tone: 1, hair: 2 }, { outfit: 'fabrica', tone: 3, hair: 3 }, { outfit: 'escritorio', tone: 3, hair: 3 },
  { outfit: 'escritorio', tone: 0, hair: 0 }, { outfit: 'fabrica', tone: 4, hair: 4 }, { outfit: 'escritorio', tone: 2, hair: 1 },
];

/** The character editor: it tries looks by itself; a touch on any choice hands it over to the visitor. */
function AvatarCard() {
  const [ref, onScreen] = useOnScreen<HTMLDivElement>();
  const [chosen, setChosen] = useState<(typeof looks)[number] | null>(null);
  const step = useCycle(looks.length, 2600, onScreen && !chosen);
  const look = chosen ?? looks[step];
  const choose = (change: Partial<(typeof looks)[number]>) => setChosen({ ...look, ...change });
  const swatch = 'size-8 rounded-full inset-ring inset-ring-black/10 transition-[scale,box-shadow] duration-150 hover:scale-110 active:scale-95 aria-checked:shadow-[0_0_0_2px_#0b241f,0_0_0_4px_#ffd166] focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-signal';

  return (
    <div ref={ref} className="flex h-full flex-col gap-5 rounded-[32px] bg-forest-900 p-6 ring-1 ring-white/10 sm:p-8">
      <div className="flex items-center justify-between gap-3">
        <h3 className="text-lg font-extrabold">Seu personagem</h3>
        <span className="rounded-full bg-white/10 px-3 py-1 text-xs font-extrabold text-mint-300">3D no app</span>
      </div>
      <div className="relative grid h-56 place-items-end overflow-hidden rounded-3xl bg-[radial-gradient(circle_at_50%_70%,rgba(127,224,166,0.35),rgba(20,105,75,0.25)_45%,transparent_75%)] ring-1 ring-white/10 sm:h-64">
        <Bust tone={look.tone} hair={look.hair} outfit={look.outfit} className="h-[92%] drop-shadow-[0_20px_30px_rgba(0,0,0,0.35)]" />
      </div>
      <div className="flex flex-col gap-4">
        <div role="radiogroup" aria-label="Roupa" className="grid grid-cols-2 gap-2">
          {(['fabrica', 'escritorio'] as const).map(outfit => (
            <button key={outfit} type="button" role="radio" aria-checked={look.outfit === outfit} onClick={() => choose({ outfit })}
              className="h-10 rounded-xl text-sm font-bold text-[#c9dbd2] ring-1 ring-white/15 transition-[background-color,color,scale] duration-200 hover:bg-white/8 active:scale-[0.97] aria-checked:bg-white aria-checked:text-forest-900 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal">
              {outfit === 'fabrica' ? 'Fábrica' : 'Escritório'}
            </button>
          ))}
        </div>
        <div className="flex items-center justify-between gap-3">
          <span id="tom-de-pele" className="text-[13px] font-semibold text-[#9fbcae]">Tom de pele</span>
          <div role="radiogroup" aria-labelledby="tom-de-pele" className="flex gap-2">
            {tones.map((colour, tone) => (
              <button key={colour} type="button" role="radio" aria-checked={look.tone === tone} aria-label={`Tom ${tone + 1}`} onClick={() => choose({ tone })} className={swatch} style={{ background: colour }} />
            ))}
          </div>
        </div>
        <div className="flex items-center justify-between gap-3">
          <span id="cor-do-cabelo" className="text-[13px] font-semibold text-[#9fbcae]">Cabelo</span>
          <div role="radiogroup" aria-labelledby="cor-do-cabelo" className="flex gap-2">
            {hairs.map((colour, hair) => (
              <button key={colour} type="button" role="radio" aria-checked={look.hair === hair} aria-label={`Cor ${hair + 1}`} onClick={() => choose({ hair })} className={swatch} style={{ background: colour }} />
            ))}
          </div>
        </div>
      </div>
      <p className="mt-auto text-[15px] leading-relaxed text-[#c9dbd2]">Cada pessoa monta o seu, nas cores da empresa. No app ele aparece em 3D, e os três primeiros sobem ao pódio do ranking com ele.</p>
    </div>
  );
}
