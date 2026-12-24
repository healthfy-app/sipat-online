import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { GameDifficulty, GameModule, GamificationGameType } from '@/api';
import { useGameScore, type FinishGame } from './gameKit';
import MemoryGame from './MemoryGame';
import OrderingGame from './OrderingGame';
import PuzzleGame from './PuzzleGame';
import QuizGame from './QuizGame';
import RiskSpottingGame from './RiskSpottingGame';
import SafeOrRiskyGame from './SafeOrRiskyGame';

// the deal the best player could hope for: everything in order, except the puzzle, dealt as one cycle so that every
// swap but the last puts a single piece in place (two at once count as one hit, worth less in the combo)
const deal = vi.hoisted(() => ({ cycle: false }));
vi.mock('./gameKit', async (importOriginal) => ({
  ...await importOriginal<typeof import('./gameKit')>(),
  shuffled: (size: number) => Array.from({ length: size }, (_, index) => (deal.cycle ? (index + 1) % size : index)),
}));

/**
 * `count` is what the ceiling of each kind is made of: questions (Quiz, Scenario), cards (SafeOrRisky), pairs (Memory),
 * risks (RiskSpotting), steps (Ordering) or the columns the game was made with, before the level (Puzzle).
 * The server's test reads the same file and checks its ceiling gives no less.
 */
interface Case { name: string; gameType: GamificationGameType; difficulty: GameDifficulty; count: number; perfectScore: number }
const cases = JSON.parse(readFileSync(resolve(process.cwd(), '../../../tests/shared/game-points.json'), 'utf8')) as Case[];

const many = <T,>(count: number, item: (index: number) => T) => Array.from({ length: count }, (_, index) => item(index));
const wait = (milliseconds: number) => act(async () => { await vi.advanceTimersByTimeAsync(milliseconds); });
const press = (name: string | RegExp) => fireEvent.click(screen.getByRole('button', { name }));

function gameOf({ gameType, difficulty, count }: Case): GameModule {
  const asks = gameType === 'Quiz' || gameType === 'Scenario';
  return {
    id: 'g', title: 'Jogo', gameType, difficulty, createdAt: '2026-11-10T00:00:00Z', usageCount: 0,
    questions: asks ? many(count, index => ({ text: `Pergunta ${index}`, options: [`certa ${index}`, `errada ${index}`], correctIndex: 0 })) : [],
    content: {
      imageUrl: 'foto.png', columns: gameType === 'Puzzle' ? count : 2,
      items: many(count, index => `etapa ${index}`),
      pairs: many(count, index => ({ first: `frente ${index}`, second: `verso ${index}` })),
      risks: many(count, index => ({ label: `risco ${index}`, x: 0, y: 0, width: 10, height: 10 })),
      cards: many(count, index => ({ text: `situação ${index}`, safe: true, explanation: null })),
    },
  };
}

const perfectPlay: Record<GamificationGameType, (game: Case) => Promise<void>> = {
  Quiz: questions,
  Scenario: questions,
  async SafeOrRisky({ count }) {
    for (let card = 0; card < count; card++) {
      await act(async () => { press('Seguro'); });
      press(card === count - 1 ? 'Ver resultado' : 'Próxima carta');
    }
  },
  async Memory({ count }) {
    await wait(4000);
    for (let pair = 0; pair < count; pair++) {
      press(`Revelar carta ${pair * 2 + 1}`);
      press(`Revelar carta ${pair * 2 + 2}`);
      await wait(1000);
    }
  },
  async RiskSpotting({ count }) {
    for (let risk = 0; risk < count; risk++) press(`Identificar risco: risco ${risk}`);
    await wait(1000);
  },
  async Puzzle() {
    const pieces = () => screen.getAllByRole('button', { name: /^Peça \d+, posição \d+/ });
    const pieceAt = (place: number) => Number(/^Peça (\d+)/.exec(pieces()[place].getAttribute('aria-label')!)![1]) - 1;
    for (let place = 0; place < pieces().length; place++) {
      if (pieceAt(place) === place) continue;
      const from = pieces().findIndex((_, other) => pieceAt(other) === place);
      fireEvent.click(pieces()[place]);
      fireEvent.click(pieces()[from]);
    }
    await wait(1000);
  },
  async Ordering() {
    press('Verificar ordem');
    await wait(1000);
  },
};

async function questions({ count }: Case) {
  for (let question = 0; question < count; question++) {
    press(new RegExp(`certa ${question}$`));
    press(/Ver resultado|Próxima/);
  }
}

function Board({ game, onFinish }: { game: GameModule; onFinish: FinishGame }) {
  const score = useGameScore(game.difficulty);
  const props = { module: game, score, onProgress: noProgress, onFinish };
  switch (game.gameType) {
    case 'Memory': return <MemoryGame {...props} />;
    case 'RiskSpotting': return <RiskSpottingGame {...props} />;
    case 'Puzzle': return <PuzzleGame {...props} />;
    case 'Ordering': return <OrderingGame {...props} />;
    case 'SafeOrRisky': return <SafeOrRiskyGame {...props} />;
    default: return <QuizGame {...props} />;
  }
}
const noProgress = () => {};

// the clock stands still: every answer is the quickest there is, with the whole bonus
beforeEach(() => { vi.useFakeTimers(); vi.setSystemTime(new Date('2026-12-07T12:00:00Z')); });
afterEach(() => { cleanup(); vi.useRealTimers(); });

describe('the points of a perfect game', () => {
  it.each(cases)('$name', async (game) => {
    deal.cycle = game.gameType === 'Puzzle';
    const finish = vi.fn<FinishGame>();
    render(<Board game={gameOf(game)} onFinish={finish} />);
    await perfectPlay[game.gameType](game);
    expect(finish).toHaveBeenCalledOnce();
    expect(finish.mock.calls[0][0].score).toBe(game.perfectScore);
  });
});
