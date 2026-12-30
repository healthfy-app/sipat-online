import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { GameModule } from '@/api';
import { useGameScore, type FinishGame } from '../gameKit';
import QuizGame from '../QuizGame';
import SafeOrRiskyGame from '../SafeOrRiskyGame';
import type { CameraReading, CameraSession } from './readings';
import { createHold } from './steady';
import { createSwing } from './swing';

/** A camera that sees what the test says, thirty times a second. */
function pretendCamera(kind: CameraSession['kind']) {
  let listener: Parameters<CameraSession['subscribe']>[0] = () => {};
  let now = 1000;
  const session: CameraSession = { kind, video: document.createElement('video'), missing: () => 0, close: () => {}, subscribe(next) { listener = next; return () => {}; } };
  const see = (reading: CameraReading | null, milliseconds: number) => act(async () => { for (let passed = 0; passed < milliseconds; passed += 33) listener(reading, now += 33); });
  return { session, lean: (tilt: number, milliseconds: number) => see({ kind: 'face', tilt }, milliseconds), show: (up: number, milliseconds: number) => see({ kind: 'hand', finger: { x: 0.5, y: 0.5 }, up }, milliseconds) };
}

const base = { id: 'g', title: 'Jogo', difficulty: 'Medium' as const, createdAt: '2026-11-10T00:00:00Z', usageCount: 0 };
const situations: GameModule = { ...base, gameType: 'SafeOrRisky', questions: [], content: { imageUrl: null, items: null, pairs: null, risks: null, columns: 2,
  cards: [{ text: 'usar o capacete', safe: true, explanation: null }, { text: 'correr na escada', safe: false, explanation: null }] } };
const questions: GameModule = { ...base, gameType: 'Quiz', content: null, questions: [{ text: 'Pergunta', options: ['uma', 'outra', 'mais uma'], correctIndex: 1 }] };

function Play({ game, camera, onFinish }: { game: GameModule; camera: CameraSession; onFinish: FinishGame }) {
  const props = { module: game, score: useGameScore('Medium'), camera, onProgress: nothing, onFinish };
  return game.gameType === 'Quiz' ? <QuizGame {...props} /> : <SafeOrRiskyGame {...props} />;
}
const nothing = () => {};
const next = () => fireEvent.click(screen.getByRole('button', { name: /Próxima|Ver resultado/ }));
afterEach(cleanup);

describe('a game in front of the camera', () => {
  it('is answered by the head, once for each leaning', async () => {
    const finish = vi.fn<FinishGame>();
    const { session, lean } = pretendCamera('face');
    render(<Play camera={session} game={situations} onFinish={finish} />);
    await lean(0, 300);
    await lean(0.4, 300);
    expect(screen.queryByText(/Acertou/)).toBeNull();
    await lean(0.4, 700);
    expect(screen.getByText(/Acertou/)).toBeInTheDocument();
    next();
    // still leaning from the first answer: it does not answer the second card
    await lean(0.4, 1500);
    expect(screen.getByText('correr na escada')).toBeInTheDocument();
    expect(screen.queryByText(/Não foi dessa vez/)).toBeNull();
    await lean(0, 400);
    await lean(-0.4, 1200);
    next();
    expect(finish.mock.calls[0][0]).toMatchObject({ hits: 2, misses: 0, answers: [{ index: 0, correct: true, chosen: 1 }, { index: 1, correct: true, chosen: 0 }] });
  });

  it('is answered by the fingers, by the number of the alternative', async () => {
    const finish = vi.fn<FinishGame>();
    const { session, show } = pretendCamera('hand');
    render(<Play camera={session} game={questions} onFinish={finish} />);
    // an open hand is none of three alternatives
    await show(5, 1500);
    await show(2, 1500);
    next();
    expect(finish.mock.calls[0][0]).toMatchObject({ hits: 1, answers: [{ index: 0, correct: true, chosen: 1 }] });
  });
});

describe('a gesture', () => {
  it('counts after it is held, through a blink of the camera, and once', () => {
    const { push } = createHold<string>(900);
    const done = (choice: string | null, from: number, to: number) => { let times = 0; for (let now = from; now <= to; now += 50) if (push(choice, now).done) times++; return times; };
    expect(done('a', 0, 500)).toBe(0);
    expect(done(null, 550, 600)).toBe(0);
    expect(done('a', 650, 3000)).toBe(1);
    expect(done(null, 3050, 3400)).toBe(0);
    expect(done('a', 3450, 4400)).toBe(1);
  });

  it('is a cut when the hand goes fast, even if the camera loses it halfway', () => {
    const swing = createSwing();
    expect(swing({ x: 0.1, y: 0.5 }, 0)).toBeNull();
    expect(swing({ x: 0.12, y: 0.5 }, 100)).toBeNull();
    expect(swing({ x: 0.7, y: 0.5 }, 300)?.map(({ x }) => x)).toEqual([0.12, 0.7]);
    expect(swing({ x: 0.1, y: 0.5 }, 900)).toBeNull();
  });
});
