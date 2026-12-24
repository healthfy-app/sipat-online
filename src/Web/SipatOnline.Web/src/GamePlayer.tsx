import { useCallback, useId, useRef, useState } from 'react';
import { MotionConfig } from 'motion/react';
import type { GameModule } from './api';
import { prefersReducedMotion, useElapsedSeconds, useGameScore, type GameOutcome, type GameResult, type HudProgress } from '@/games/gameKit';
import { GameCountdown } from '@/games/GameCountdown';
import { GameFrame } from '@/games/GameFrame';
import { GameHud } from '@/games/GameHud';
import { GameIntro } from '@/games/GameIntro';
import { GameSurface } from '@/games/GameSurface';
import { GameVictory } from '@/games/GameVictory';
import { stageButton } from '@/games/stageLooks';
import { levelOf } from '@/games/difficulty';
import MemoryGame from '@/games/MemoryGame';
import OrderingGame from '@/games/OrderingGame';
import PuzzleGame from '@/games/PuzzleGame';
import QuizGame from '@/games/QuizGame';
import RiskSpottingGame from '@/games/RiskSpottingGame';
import SafeOrRiskyGame from '@/games/SafeOrRiskyGame';

export type { GameOutcome } from '@/games/gameKit';

/** The games drawn straight on the green stage; the others play on a white card over it. */
const onStage = new Set<GameModule['gameType']>(['Quiz', 'Scenario', 'SafeOrRisky']);

const boards = {
  Quiz: QuizGame, Scenario: QuizGame, RiskSpotting: RiskSpottingGame, Memory: MemoryGame, Puzzle: PuzzleGame, Ordering: OrderingGame, SafeOrRisky: SafeOrRiskyGame,
} as const;

function isPlayable(module: GameModule) {
  const content = module.content;
  switch (module.gameType) {
    case 'Quiz': case 'Scenario': return module.questions.length > 0;
    case 'RiskSpotting': return !!content?.imageUrl && !!content.risks?.length;
    case 'Memory': return !!content?.pairs?.length;
    case 'Puzzle': return !!content?.imageUrl;
    case 'Ordering': return (content?.items?.length ?? 0) >= 2;
    case 'SafeOrRisky': return !!content?.cards?.some(card => card.text.trim());
  }
}

/**
 * Plays a module: opening screen, countdown, the board with a live scoreboard, then the result.
 * It can always be skipped and never blocks the course. Where it is really played (`onFinished`), each try that ends
 * is told with the best result of the sitting, which is what the ranking keeps; a game finished once is done, so
 * leaving a later try halfway still closes it as completed. Without `onFinished` it is only being tried out.
 */
export default function GamePlayer({ module, onClose, onFinished, onReact }: {
  module: GameModule; onClose: (outcome?: GameOutcome) => void;
  onFinished?: (best: GameResult) => void;
  /** The participant's answer to "Gostou deste jogo?", asked on the result screen. */
  onReact?: (liked: boolean | null) => void;
}) {
  const [attempt, setAttempt] = useState(0);
  const best = useRef<GameResult | null>(null);
  const handlers = useRef({ onClose, onFinished });
  handlers.current = { onClose, onFinished };
  const record = useCallback((result: GameResult) => {
    const improved = !best.current || result.score > best.current.score;
    if (improved) { best.current = result; handlers.current.onFinished?.(result); }
    return { points: (best.current ?? result).score, improved };
  }, []);
  const close = useCallback((outcome?: GameOutcome) => handlers.current.onClose(outcome === 'skipped' && best.current ? 'completed' : outcome), []);
  return <MotionConfig reducedMotion="user">
    <GameSession key={attempt} module={module} onClose={close} onReact={onReact} onReplay={() => setAttempt(value => value + 1)}
      onResult={record} ranked={!!onFinished && !!module.countsForRanking} replay={attempt > 0} />
  </MotionConfig>;
}

function GameSession({ module, onClose, onReplay, replay, onResult, ranked, onReact }: {
  module: GameModule; onClose: (outcome?: GameOutcome) => void; onReplay: () => void; replay: boolean;
  onResult: (result: GameResult) => { points: number; improved: boolean }; ranked: boolean; onReact?: (liked: boolean | null) => void;
}) {
  const titleId = useId();
  const [phase, setPhase] = useState<'intro' | 'countdown' | 'play' | 'done'>(replay ? 'play' : 'intro');
  const [result, setResult] = useState<GameResult | null>(null);
  const [standing, setStanding] = useState<{ points: number; improved: boolean } | null>(null);
  const [progress, setProgress] = useState<HudProgress | null>(null);
  const score = useGameScore(levelOf(module));
  const seconds = useElapsedSeconds(phase === 'play');
  const onProgress = useCallback((next: HudProgress) => setProgress(next), []);
  const startPlaying = useCallback(() => setPhase('play'), []);
  const skip = () => onClose('skipped');

  if (!isPlayable(module)) return <GameFrame module={module} onSkip={skip} showSkip={false} titleId={titleId}>
    <div className="grid justify-items-start gap-4 px-5 pt-1 pb-6 @lg:px-6" role="alert">
      <p className="m-0 text-white/85">Este jogo precisa de conteúdo. Peça à operação para revisar a configuração.</p>
      <button className={stageButton.quiet} onClick={skip} type="button">Pular atividade</button>
    </div>
  </GameFrame>;

  const Board = boards[module.gameType];
  const board = <Board module={module} onFinish={outcome => {
    const finished = { ...outcome, seconds };
    setResult(finished); setStanding(onResult(finished)); setPhase('done');
  }} onProgress={onProgress} score={score} />;
  return <GameFrame module={module} onSkip={skip} showSkip={phase !== 'done'} titleId={titleId}>
    {phase === 'intro' && <GameIntro module={module} onStart={() => setPhase(prefersReducedMotion() ? 'play' : 'countdown')} ranked={ranked} />}
    {phase === 'countdown' && <GameCountdown onDone={startPlaying} />}
    {phase === 'play' && <>
      <GameHud gainId={score.gainId} lastGain={score.lastGain} progress={progress} score={score.score} seconds={seconds} streak={score.streak} />
      {onStage.has(module.gameType) ? board : <GameSurface>{board}</GameSurface>}
    </>}
    {phase === 'done' && result && <GameVictory onContinue={() => onClose('completed')} onReact={onReact} onReplay={onReplay}
      ranking={ranked && standing ? standing : undefined} result={result} />}
  </GameFrame>;
}
