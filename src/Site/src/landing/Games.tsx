import { Brain, Building2, Gift, Layers, Lightbulb, ListOrdered, MessageCircleQuestion, PackageOpen, Puzzle, Scissors, Search, Signpost, TextCursorInput, TextSearch, Trophy, Users } from 'lucide-react';
import { useState, type KeyboardEvent } from 'react';
import { container } from '../components/ui';
import { cn } from '../lib/cn';
import { Reveal, useCycle, useOnScreen } from '../lib/motion';
import { metal } from '../plans';
import { FromPlan, Heading } from './parts';
import podiumShot from './podio-ranking.webp';
import { isPerson, Portrait } from './Portrait';

/** The twelve kinds of game of the platform (games/gameTypes.ts in src/Web), in the order the platform lists them. */
const kinds = [
  { icon: MessageCircleQuestion, name: 'Quiz', text: 'Perguntas sobre o vídeo que acabou de passar.' },
  { icon: Signpost, name: 'Simulador de cenários', text: 'Uma situação do dia a dia e a decisão certa a tomar.' },
  { icon: Search, name: 'Caça aos riscos', text: 'Encontre os perigos escondidos na cena.' },
  { icon: Brain, name: 'Jogo da memória', text: 'A foto do EPI de um lado, o que ele protege do outro.' },
  { icon: Puzzle, name: 'Quebra-cabeça', text: 'Monte a capa do vídeo, peça por peça.' },
  { icon: Layers, name: 'Seguro ou arriscado?', text: 'Situação por situação, decida rápido.' },
  { icon: ListOrdered, name: 'Ordenação', text: 'Coloque os passos na ordem certa.' },
  { icon: PackageOpen, name: 'Separa certo', text: 'Cada carta vai para a caixa certa, como na coleta seletiva.' },
  { icon: TextCursorInput, name: 'Complete a frase', text: 'A palavra que falta entra no lugar com um toque.' },
  { icon: TextSearch, name: 'Caça-palavras', text: 'Cada palavra achada mostra o que ela quer dizer.' },
  { icon: Lightbulb, name: 'Palavra secreta', text: 'Uma dica e as letras para descobrir a palavra.' },
  { icon: Scissors, name: 'Corta o risco', text: 'As situações passam na tela: corte as arriscadas.' },
];

export function Games() {
  return (
    <section id="jogos" className="relative isolate overflow-clip bg-forest-950 py-16 text-white lg:py-20">
      <div aria-hidden="true" className="pointer-events-none absolute -top-40 left-1/2 -z-10 size-[900px] -translate-x-1/2 rounded-full bg-[radial-gradient(closest-side,--alpha(var(--color-fern-430)/28%),transparent)]" />
      <div className={container}>
        <Heading light eyebrow="Gamificação" parts={[{ text: 'Jogos que fazem pensar e ' }, { text: 'um ranking que movimenta a empresa.', accent: true }]}
          lead="Mais de 200 jogos prontos entram entre os vídeos, em três níveis. Cada acerto vale pontos, e o ranking mostra quem está na frente: pessoas, setores e unidades." />
        <ul className="mt-10 grid grid-cols-1 gap-3 sm:grid-cols-2 lg:mt-12 lg:grid-cols-4">
          {kinds.map((kind, index) => (
            <Reveal as="li" key={kind.name} delay={(index % 4) * 60} className="grid grid-cols-[auto_minmax(0,1fr)] items-start gap-x-4 gap-y-1 rounded-3xl bg-white/[0.04] p-4 ring-1 ring-white/10 sm:grid-cols-1 sm:gap-y-3 sm:p-6">
              <span className="row-span-2 grid size-11 place-items-center rounded-2xl bg-signal/12 text-signal sm:row-span-1"><kind.icon aria-hidden="true" className="size-[22px]" /></span>
              <span className="text-lg font-extrabold">{kind.name}</span>
              <span className="text-[15px] leading-relaxed text-moss-165">{kind.text}</span>
            </Reveal>
          ))}
          <Reveal as="li" delay={240} className="flex flex-col gap-4 rounded-3xl bg-signal p-6 text-forest-900 sm:col-span-2 sm:flex-row sm:items-center sm:gap-6 lg:col-span-4">
            <span className="font-display text-[28px] font-extrabold leading-none tracking-[-0.02em]">Três níveis</span>
            <span className="text-[15px] font-semibold leading-relaxed sm:flex-1">O mesmo assunto, do mais fácil ao mais desafiador.</span>
            <span className="flex flex-wrap gap-1.5 text-[13px] font-extrabold">
              {['Fácil', 'Médio', 'Difícil'].map(level => <span key={level} className="rounded-full bg-forest-900/10 px-3 py-1">{level}</span>)}
            </span>
          </Reveal>
        </ul>
        <div className="mt-5 grid gap-5 lg:grid-cols-[minmax(0,1.3fr)_minmax(0,1fr)]">
          <Reveal><RankingStage /></Reveal>
          <Reveal delay={120}><PodiumCard /></Reveal>
        </div>
        <Reveal className="mt-8"><FromPlan having="games" light /></Reveal>
      </div>
    </section>
  );
}

type Board = 'Pessoas' | 'Setores' | 'Unidades';
const boardNames: Board[] = ['Pessoas', 'Setores', 'Unidades'];

interface Entry { name: string; group?: string; points: number }

/**
 * The example company's ranking. The people are the ones of the real podium in the picture beside it (podio-ranking.webp),
 * with the same places, points and sectors, and "você" is who the picture marks: the two cards tell one story. A sector
 * or a unit scores the average of its people, so its points stay below the best person's.
 */
const boards: Record<Board, { entries: Entry[]; mine: { place: number; name: string; points: number } }> = {
  Pessoas: {
    entries: [
      { name: 'Carlos Lima', group: 'Produção', points: 1020 },
      { name: 'Paula Rocha', group: 'Expedição', points: 910 },
      { name: 'Maria Souza', group: 'Qualidade', points: 840 },
      { name: 'Pedro Alves', group: 'Produção', points: 795 },
      { name: 'Carla Dias', group: 'RH', points: 760 },
    ],
    mine: { place: 3, name: 'Você', points: 840 },
  },
  Setores: {
    entries: [
      { name: 'Expedição', group: 'Fábrica', points: 812 }, { name: 'RH', group: 'Escritório', points: 774 },
      { name: 'Qualidade', group: 'Fábrica', points: 683 }, { name: 'Manutenção', group: 'Fábrica', points: 577 },
      { name: 'Financeiro', group: 'Escritório', points: 458 },
    ],
    mine: { place: 3, name: 'Seu setor: Qualidade', points: 683 },
  },
  Unidades: {
    entries: [
      { name: 'Campinas', points: 701 }, { name: 'Betim', points: 663 }, { name: 'Recife', points: 620 },
      { name: 'Joinville', points: 596 }, { name: 'Manaus', points: 542 },
    ],
    mine: { place: 2, name: 'Sua unidade: Betim', points: 663 },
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
            <p className="text-[13px] text-moss-231">Exemplo · Boa Safra</p>
          </div>
        </div>
        <div role="tablist" aria-label="Ranking por" onKeyDown={move} className="relative grid grid-cols-3 rounded-2xl bg-white/[0.06] p-1 text-[13px] font-bold">
          <span aria-hidden="true" className="absolute inset-y-1 left-1 w-[calc((100%-0.5rem)/3)] rounded-xl bg-white transition-[translate] duration-500 ease-in-out" style={{ translate: `${index * 100}% 0` }} />
          {boardNames.map(name => (
            <button key={name} id={`aba-${name}`} type="button" role="tab" aria-selected={name === board} aria-controls="ranking-quadro" tabIndex={name === board ? 0 : -1} onClick={() => setPicked(name)}
              className="relative z-10 rounded-xl px-3.5 py-2 text-moss-125 transition-colors duration-300 aria-selected:text-forest-900 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal">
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
              <span className="w-6 text-sm font-extrabold text-moss-231 tabular-nums">{row + 4}º</span>
              <span className="min-w-0 flex-1 truncate text-sm font-bold">{entry.name}{entry.group && <span className="font-medium text-moss-231"> · {entry.group}</span>}</span>
              <span className="text-sm font-extrabold tabular-nums">{points(entry.points)}</span>
            </div>
          ))}
          <div className="flex items-center gap-3 rounded-2xl bg-signal/12 px-4 py-3 ring-1 ring-signal/40 motion-safe:animate-caption" style={{ animationDelay: '620ms' }}>
            <span className="w-6 text-sm font-extrabold text-signal tabular-nums">{mine.place}º</span>
            <span className="min-w-0 flex-1 truncate text-sm font-bold text-signal">{mine.name}</span>
            <span className="text-sm font-extrabold tabular-nums text-signal">{points(mine.points)}</span>
          </div>
        </div>
        {/* both notes take their room on every tab: the tabs change by themselves, and the page below must not move */}
        <div className="grid text-[13px] text-moss-231">
          <p className={cn('col-start-1 row-start-1', groups && 'invisible')}>Cada jogo guarda a melhor pontuação de cada pessoa.</p>
          <p className={cn('col-start-1 row-start-1', !groups && 'invisible')}>Setores e unidades disputam pela média de pontos por pessoa: um grupo pequeno disputa de igual com um grande.</p>
        </div>
      </div>

      <p className="flex items-start gap-3 rounded-2xl bg-white/[0.06] p-4 text-sm leading-relaxed text-moss-89">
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
        {board === 'Pessoas' && isPerson(entry.name)
          ? <Portrait person={entry.name} className="size-14" />
          : <Icon className="size-6 text-mint-300" />}
      </span>
      <span className="w-full truncate text-center text-[13px] font-bold">{entry.name}</span>
      <span className="text-xs font-semibold text-moss-231 tabular-nums">{points(entry.points)}</span>
      <span className={cn('grid w-full origin-bottom place-items-start justify-center rounded-t-2xl pt-3 font-display text-2xl font-extrabold motion-safe:animate-grow-y', step.height, step.metal)} style={{ animationDelay: `${step.delay}ms` }}>
        {place + 1}º
      </span>
    </div>
  );
}

/**
 * The real podium of the ranking in the app, with the 3D character of each of the first three (Characters.tsx tells what
 * a character is). The picture is only the podium, with nothing behind it, and is shown whole whatever the shape of the
 * card.
 */
function PodiumCard() {
  return (
    <div className="flex h-full flex-col gap-5 rounded-[32px] bg-forest-900 p-6 ring-1 ring-white/10 sm:p-8">
      <div className="flex items-center justify-between gap-3">
        <h3 className="text-lg font-extrabold">O pódio do ranking</h3>
        <span className="rounded-full bg-white/10 px-3 py-1 text-xs font-extrabold text-mint-300">3D no app</span>
      </div>
      <div className="relative min-h-[300px] flex-1 overflow-hidden rounded-3xl bg-moss-737 ring-1 ring-white/10">
        <img src={podiumShot} width={939} height={1040} loading="lazy" decoding="async"
          alt="O pódio do ranking no app: os três primeiros com o personagem 3D de cada um, nas cores e com a logo da empresa."
          className="absolute inset-0 size-full object-contain p-5" />
      </div>
      <p className="text-[15px] leading-relaxed text-moss-125">Os três primeiros sobem ao pódio com o personagem que montaram, no uniforme da empresa. Quem vem depois aparece logo abaixo, com o nome e o setor.</p>
    </div>
  );
}
