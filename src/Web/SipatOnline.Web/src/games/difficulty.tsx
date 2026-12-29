import { Timer } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import type { GameDifficulty, GamificationGameType } from '@/api';
import { cn } from '@/lib/utils';

export const difficulties: { value: GameDifficulty; label: string }[] = [
  { value: 'Easy', label: 'Fácil' },
  { value: 'Medium', label: 'Médio' },
  { value: 'Hard', label: 'Difícil' },
];

/** A game made before the levels existed is a medium one: it plays as it always did. */
export const levelOf = (module: { difficulty?: GameDifficulty | null }): GameDifficulty => module.difficulty ?? 'Medium';
export const levelLabel = (level: GameDifficulty) => difficulties.find(item => item.value === level)!.label;

/** How long the hard level gives for each answer, in seconds. */
export const hardSeconds = { question: 20, card: 12 } as const;

const scoring: Record<GameDifficulty, string> = {
  Easy: 'Errar não quebra o combo e as estrelas saem com menos acertos. Vale menos pontos.',
  Medium: 'O nível comum do jogo.',
  Hard: 'As estrelas pedem mais acertos. Vale mais pontos.',
};
const changes: Partial<Record<GamificationGameType, Partial<Record<GameDifficulty, string>>>> = {
  Quiz: { Easy: 'Menos alternativas erradas em cada pergunta.', Hard: `${hardSeconds.question} segundos para cada resposta.` },
  Scenario: { Easy: 'Menos atitudes erradas em cada situação.', Hard: `${hardSeconds.question} segundos para cada resposta.` },
  SafeOrRisky: { Hard: `${hardSeconds.card} segundos para cada carta.` },
  Memory: { Easy: 'As cartas aparecem por 4 segundos antes de começar.', Hard: 'As cartas erradas viram de volta mais rápido.' },
  Puzzle: { Easy: 'Menos peças, até o mínimo de 4, e a imagem aparece de leve no fundo.', Hard: 'Mais peças e sem ver a imagem.' },
  Ordering: { Easy: 'A primeira etapa já vem no lugar.', Hard: 'Não mostra quais etapas estão no lugar certo.' },
  RiskCut: { Easy: 'Mais tempo para ler cada situação.', Hard: 'Menos tempo para ler cada situação.' },
  Sorting: { Easy: 'Só duas caixas abertas em cada carta.', Hard: `${hardSeconds.card} segundos para cada carta.` },
  FillGap: { Easy: 'Só duas palavras para escolher.', Hard: `Mais palavras para escolher e ${hardSeconds.question} segundos para cada frase.` },
  WordSearch: { Easy: 'As palavras ficam só deitadas ou em pé.', Hard: 'Aparece só a dica de cada palavra, que pode estar de trás para a frente.' },
  SecretWord: { Easy: 'A primeira letra já vem aberta.', Hard: 'São 4 luzes em vez de 6.' },
};

/** What a level changes in a kind of game, for who makes it and who plays it. */
export const levelHint = (type: GamificationGameType, level: GameDifficulty) => [changes[type]?.[level], scoring[level]].filter(Boolean).join(' ');
/** The same, in one line of the opening screen; nothing at the medium level. */
export const levelRule = (type: GamificationGameType, level: GameDifficulty) => changes[type]?.[level] ?? null;

/** The level on the opening screen of a game: three bars, as many lit as it is hard. */
export function LevelBadge({ level, className }: { level: GameDifficulty; className?: string }) {
  const lit = level === 'Easy' ? 1 : level === 'Medium' ? 2 : 3;
  return <span className={cn('inline-flex items-center gap-1.5 rounded-full bg-white/10 px-3 py-1 text-sm font-bold text-white ring-1 ring-white/20 ring-inset', className)}>
    <span aria-hidden="true" className="flex items-end gap-0.5">
      {[1, 2, 3].map(bar => <span className={cn('w-1 rounded-full', bar <= lit ? 'bg-signal' : 'bg-white/25')} key={bar} style={{ height: `${bar * 3 + 3}px` }} />)}
    </span>
    Nível {levelLabel(level).toLowerCase()}
  </span>;
}

/**
 * The clock of one answer, at the hard level. It starts over with `turn` and stops while `running` is off; when it
 * reaches the end it calls `onEnd` once. Null when there is no clock.
 */
export function useAnswerClock(seconds: number | null, turn: number, running: boolean, onEnd: () => void): number | null {
  const [left, setLeft] = useState(seconds ?? 0);
  const end = useRef(onEnd);
  end.current = onEnd;
  useEffect(() => { if (seconds !== null) setLeft(seconds); }, [seconds, turn]);
  useEffect(() => {
    if (seconds === null || !running) return;
    const until = Date.now() + seconds * 1000;
    const timer = window.setInterval(() => {
      const remaining = Math.max(0, Math.ceil((until - Date.now()) / 1000));
      setLeft(remaining);
      if (remaining === 0) { window.clearInterval(timer); end.current(); }
    }, 250);
    return () => window.clearInterval(timer);
  }, [seconds, turn, running]);
  return seconds === null ? null : left;
}

export function AnswerClock({ left, total }: { left: number | null; total: number }) {
  if (left === null) return null;
  const low = left <= 5;
  return <div className="flex items-center gap-2.5" role="timer">
    <span className={cn('inline-flex items-center gap-1.5 font-display text-sm font-bold tabular-nums', low ? 'text-coral-162' : 'text-white')}>
      <Timer aria-hidden="true" className="size-4" />{left} s
    </span>
    <span aria-hidden="true" className="h-1.5 min-w-0 flex-1 overflow-hidden rounded-full bg-white/15">
      <span className={cn('block h-full rounded-full transition-[width] duration-300 ease-linear', low ? 'bg-coral-162' : 'bg-signal')} style={{ width: `${left / total * 100}%` }} />
    </span>
  </div>;
}
