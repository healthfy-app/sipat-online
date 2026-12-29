import { useCallback, useEffect, useId, useRef, useState } from 'react';
import { MotionConfig } from 'motion/react';
import { CameraOff } from 'lucide-react';
import type { GameModule } from '@/api';
import { CameraCheck } from './camera/CameraCheck';
import { cameraUses } from './camera/cameraUses';
import type { CameraSession } from './camera/readings';
import { cameraReady } from './camera/support';
import { prefersReducedMotion, useElapsedSeconds, useGameScore, type GameOutcome, type GameResult, type HudProgress } from './gameKit';
import { GameCountdown } from './GameCountdown';
import { GameFrame } from './GameFrame';
import { GameHud } from './GameHud';
import { GameIntro } from './GameIntro';
import { GameSurface } from './GameSurface';
import { GameVictory } from './GameVictory';
import { stageButton } from './stageLooks';
import { levelOf } from './difficulty';
import { isPlayable } from './isPlayable';
import MemoryGame from './MemoryGame';
import { warmPictures } from './memory/warmPictures';
import OrderingGame from './OrderingGame';
import PuzzleGame from './PuzzleGame';
import QuizGame from './QuizGame';
import RiskSpottingGame from './RiskSpottingGame';
import RiskCutGame from './cut/RiskCutGame';
import SafeOrRiskyGame from './SafeOrRiskyGame';
import SortingGame from './sorting/SortingGame';
import FillGapGame from './words/FillGapGame';
import SecretWordGame from './words/SecretWordGame';
import WordSearchGame from './words/WordSearchGame';

export type { GameOutcome } from './gameKit';

/** The games drawn for a light ground: they play on a white card over the green stage. */
const onCard = new Set<GameModule['gameType']>(['RiskSpotting', 'Ordering']);

const boards = {
  Quiz: QuizGame, Scenario: QuizGame, RiskSpotting: RiskSpottingGame, Memory: MemoryGame, Puzzle: PuzzleGame, Ordering: OrderingGame, SafeOrRisky: SafeOrRiskyGame,
  RiskCut: RiskCutGame, Sorting: SortingGame, FillGap: FillGapGame, WordSearch: WordSearchGame, SecretWord: SecretWordGame,
} as const;

/** With what a game is played: the finger (the mouse, the keys) or, where it can be, the camera. */
type PlayedBy = 'touch' | 'camera';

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
  const [attempt, setAttempt] = useState<{ number: number; by: PlayedBy | null }>({ number: 0, by: null });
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
    <GameSession again={attempt.by} key={attempt.number} module={module} onClose={close} onReact={onReact} onReplay={by => setAttempt({ number: attempt.number + 1, by })}
      onResult={record} ranked={!!onFinished && !!module.countsForRanking} />
  </MotionConfig>;
}

function GameSession({ module, onClose, onReplay, again, onResult, ranked, onReact }: {
  module: GameModule; onClose: (outcome?: GameOutcome) => void; onReplay: (by: PlayedBy) => void;
  /** How it was played the last time, when it is played again; null the first time. */
  again: PlayedBy | null;
  onResult: (result: GameResult) => { points: number; improved: boolean }; ranked: boolean; onReact?: (liked: boolean | null) => void;
}) {
  const titleId = useId();
  const [phase, setPhase] = useState<'intro' | 'camera' | 'countdown' | 'play' | 'done'>(again === null ? 'intro' : again === 'camera' ? 'camera' : 'play');
  const cameraUse = cameraReady() ? cameraUses[module.gameType] : undefined;
  const [camera, setCamera] = useState<CameraSession | null>(null);
  // off as soon as the game has no more use for it: at its end, when the person goes on without it, and on the way out
  useEffect(() => () => camera?.close(), [camera]);
  useEffect(() => { warmPictures(module); }, [module]);
  const by = useRef<PlayedBy>('touch');
  const [result, setResult] = useState<GameResult | null>(null);
  const [standing, setStanding] = useState<{ points: number; improved: boolean } | null>(null);
  const [progress, setProgress] = useState<HudProgress | null>(null);
  const score = useGameScore(levelOf(module));
  const seconds = useElapsedSeconds(phase === 'play');
  const onProgress = useCallback((next: HudProgress) => setProgress(next), []);
  const startPlaying = useCallback(() => setPhase('play'), []);
  function begin(opened: CameraSession | null) {
    by.current = opened ? 'camera' : 'touch';
    setCamera(opened); setPhase(again || prefersReducedMotion() ? 'play' : 'countdown');
  }
  const skip = () => onClose('skipped');

  if (!isPlayable(module)) return <GameFrame module={module} onSkip={skip} showSkip={false} titleId={titleId}>
    <div className="grid justify-items-start gap-4 px-5 pt-1 pb-6 @lg:px-6" role="alert">
      <p className="m-0 text-white/85">Este jogo precisa de conteúdo. Peça à operação para revisar a configuração.</p>
      <button className={stageButton.quiet} onClick={skip} type="button">Pular atividade</button>
    </div>
  </GameFrame>;

  const Board = boards[module.gameType];
  const board = <Board camera={camera} module={module} onFinish={outcome => {
    const finished = { ...outcome, seconds };
    setCamera(null); setResult(finished); setStanding(onResult(finished)); setPhase('done');
  }} onProgress={onProgress} score={score} />;
  return <GameFrame module={module} onSkip={skip} showSkip={phase !== 'done'} titleId={titleId}>
    {phase === 'intro' && <GameIntro camera={cameraUse} module={module} onCamera={() => setPhase('camera')} onStart={() => begin(null)} ranked={ranked} />}
    {phase === 'camera' && cameraUse && <CameraCheck onReady={begin} onWithout={() => begin(null)} practised={again === 'camera'} use={cameraUse} />}
    {phase === 'countdown' && <GameCountdown onDone={startPlaying} />}
    {phase === 'play' && <>
      <GameHud gainId={score.gainId} lastGain={score.lastGain} progress={progress} score={score.score} seconds={seconds} streak={score.streak} />
      {onCard.has(module.gameType) ? <GameSurface>{board}</GameSurface> : board}
      {camera && <button className="m-0 mx-auto mb-3 inline-flex min-h-10 cursor-pointer items-center gap-2 rounded-full border-0 bg-transparent px-4 text-[0.9375rem] font-semibold text-white/75 transition-colors hover:bg-white/10 hover:text-white focus-visible:outline-2 focus-visible:outline-signal"
        onClick={() => { by.current = 'touch'; setCamera(null); }} type="button"><CameraOff aria-hidden="true" className="size-4" />Desligar a câmera</button>}
    </>}
    {phase === 'done' && result && <GameVictory onContinue={() => onClose('completed')} onReact={onReact} onReplay={() => onReplay(by.current)}
      ranking={ranked && standing ? standing : undefined} result={result} />}
  </GameFrame>;
}
