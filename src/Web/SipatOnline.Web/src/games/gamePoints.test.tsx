import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { GameDifficulty, GameModule, GamificationGameType } from '@/api';
import RiskCutGame from './cut/RiskCutGame';
import { useGameScore, type FinishGame } from './gameKit';
import MemoryGame from './MemoryGame';
import OrderingGame from './OrderingGame';
import PuzzleGame from './PuzzleGame';
import QuizGame from './QuizGame';
import RiskSpottingGame from './RiskSpottingGame';
import SafeOrRiskyGame from './SafeOrRiskyGame';
import SortingGame from './sorting/SortingGame';
import FillGapGame from './words/FillGapGame';
import SecretWordGame from './words/SecretWordGame';
import WordSearchGame from './words/WordSearchGame';

// the deal the best player could hope for: everything in order
vi.mock('./gameKit', async (importOriginal) => ({
  ...await importOriginal<typeof import('./gameKit')>(),
  shuffled: (size: number) => Array.from({ length: size }, (_, index) => index),
}));

/**
 * `count` is what the ceiling of each kind is made of: questions (Quiz, Scenario), cards (SafeOrRisky, RiskCut, Sorting),
 * pairs (Memory, WordSearch, SecretWord), risks (RiskSpotting), steps (Ordering), sentences (FillGap) or the columns the
 * game was made with, before the level (Puzzle).
 * The server's test reads the same file and checks its ceiling gives no less.
 */
interface Case { name: string; gameType: GamificationGameType; difficulty: GameDifficulty; count: number; perfectScore: number }
const cases = JSON.parse(readFileSync(resolve(process.cwd(), '../../../tests/shared/game-points.json'), 'utf8')) as Case[];

/** Words that go on a board, for the games made of them. */
const words = ['capacete', 'luva', 'botina', 'cinto', 'óculos', 'avental', 'máscara', 'protetor', 'extintor', 'alarme', 'placa', 'cone'];
const onBoard = (index: number) => words[index].normalize('NFD').replace(/[^a-z]/g, '').toUpperCase();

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
      items: many(count, index => gameType === 'FillGap' ? `Use [${words[index]}] na tarefa ${index}` : `etapa ${index}`),
      pairs: many(count, index => ({ first: words[index], second: `verso ${index}` })),
      risks: many(count, index => ({ label: `risco ${index}`, x: 0, y: 0, width: 10, height: 10 })),
      cards: many(count, index => ({ text: `situação ${index}`, safe: gameType !== 'RiskCut' || index % 2 === 0, explanation: null })),
      groups: [{ label: 'caixa 0', items: ['carta 0'] }, { label: 'caixa 1', items: many(count - 1, index => `carta ${index + 1}`) }],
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
    await wait(1000);
  },
  async RiskSpotting({ count }) {
    for (let risk = 0; risk < count; risk++) press(`Identificar risco: risco ${risk}`);
    await wait(1000);
  },
  async Puzzle() {
    const places = screen.getAllByRole('button', { name: /^Posição \d+$/ }).length;
    for (let piece = 1; piece <= places; piece++) {
      press(`Peça ${piece}`);
      press(`Posição ${piece}`);
    }
    await wait(1000);
  },
  async Ordering() {
    press('Verificar ordem');
    await wait(1000);
  },
  async RiskCut({ count }) {
    for (let card = 0; card < count; card++) {
      press(card % 2 === 0 ? 'Deixar passar' : 'Cortar');
      await wait(1000);
    }
  },
  async Sorting({ count }) {
    for (let card = 0; card < Math.min(count, 16); card++) {
      press(card === 0 ? 'caixa 0' : 'caixa 1');
      await wait(700);
    }
  },
  async FillGap({ count }) {
    for (let sentence = 0; sentence < count; sentence++) {
      press(words[sentence]);
      press(/Ver resultado|Próxima/);
    }
  },
  async WordSearch({ count }) {
    for (let word = 0; word < Math.min(count, 8); word++) lineOver(onBoard(word));
    await wait(2000);
  },
  async SecretWord({ count }) {
    for (let word = 0; word < Math.min(count, 5); word++) {
      for (const key of new Set(onBoard(word))) fireEvent.keyDown(window, { key });
      press(/Ver resultado|Próxima/);
    }
  },
};

async function questions({ count }: Case) {
  for (let question = 0; question < count; question++) {
    press(new RegExp(`certa ${question}$`));
    press(/Ver resultado|Próxima/);
  }
}

/** Finds the word on the board and draws the line over it by the arrows. */
function lineOver(word: string) {
  const board = screen.getByRole('application');
  const letters = [...board.querySelectorAll('span')].map(letter => letter.textContent);
  const size = Math.sqrt(letters.length);
  const steps = [-1, 0, 1].flatMap(down => [-1, 0, 1].map(along => ({ down, along }))).filter(({ down, along }) => down || along);
  const read = (row: number, column: number) => row >= 0 && column >= 0 && row < size && column < size ? letters[row * size + column] : '';
  for (let start = 0; start < letters.length; start++) {
    const row = Math.floor(start / size);
    const column = start % size;
    const step = steps.find(({ down, along }) => [...word].every((letter, at) => read(row + down * at, column + along * at) === letter));
    if (!step) continue;
    walk(board, -size, -size);
    walk(board, row, column);
    fireEvent.keyDown(board, { key: 'Enter' });
    walk(board, step.down * (word.length - 1), step.along * (word.length - 1));
    fireEvent.keyDown(board, { key: 'Enter' });
    return;
  }
  throw new Error(`${word} is not on the board`);
}

function walk(board: HTMLElement, down: number, along: number) {
  for (let step = 0; step < Math.abs(down); step++) fireEvent.keyDown(board, { key: down > 0 ? 'ArrowDown' : 'ArrowUp' });
  for (let step = 0; step < Math.abs(along); step++) fireEvent.keyDown(board, { key: along > 0 ? 'ArrowRight' : 'ArrowLeft' });
}

function Board({ game, onFinish }: { game: GameModule; onFinish: FinishGame }) {
  const score = useGameScore(game.difficulty);
  const props = { module: game, score, camera: null, onProgress: noProgress, onFinish };
  switch (game.gameType) {
    case 'Memory': return <MemoryGame {...props} />;
    case 'RiskSpotting': return <RiskSpottingGame {...props} />;
    case 'Puzzle': return <PuzzleGame {...props} />;
    case 'Ordering': return <OrderingGame {...props} />;
    case 'SafeOrRisky': return <SafeOrRiskyGame {...props} />;
    case 'RiskCut': return <RiskCutGame {...props} />;
    case 'Sorting': return <SortingGame {...props} />;
    case 'FillGap': return <FillGapGame {...props} />;
    case 'WordSearch': return <WordSearchGame {...props} />;
    case 'SecretWord': return <SecretWordGame {...props} />;
    default: return <QuizGame {...props} />;
  }
}
const noProgress = () => {};

// the clock stands still: every answer is the quickest there is, with the whole bonus
beforeEach(() => { vi.useFakeTimers(); vi.setSystemTime(new Date('2026-12-07T12:00:00Z')); });
afterEach(() => { cleanup(); vi.useRealTimers(); });

describe('the points of a perfect game', () => {
  it.each(cases)('$name', async (game) => {
    const finish = vi.fn<FinishGame>();
    render(<Board game={gameOf(game)} onFinish={finish} />);
    await perfectPlay[game.gameType](game);
    expect(finish).toHaveBeenCalledOnce();
    expect(finish.mock.calls[0][0].score).toBe(game.perfectScore);
  });
});
